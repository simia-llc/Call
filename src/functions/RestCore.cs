// Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

// Turn JSON into the target's declared input types, then use the normal server caller.
// Positional and named REST requests share this code so their behavior stays the same.
// include: shared/Details.cs
// include: shared/UseCall.cs
// include: shared/RestGate.cs
var throwErrors = ThrowErrors(iErrorMode);
var watch = System.Diagnostics.Stopwatch.StartNew();
oSuccess = false;
oDetails = NewDetails(iLibrary, iFunction);
oOutputs = new DataSet("CallOutputs");
var outputTable = oOutputs.Tables.Add("Outputs");
outputTable.Columns.Add("Index", typeof(int));
outputTable.Columns.Add("Name", typeof(string));
outputTable.Columns.Add("Value", typeof(object));
var stage = "Access";
var dispatched = false;

// Reject duplicate JSON names instead of silently choosing one of their values.
Action<System.Text.Json.JsonElement> CheckProperties = value =>
{
    // Traverse with an explicit stack so validation does not impose a call-stack depth limit.
    var pending = new Stack<System.Text.Json.JsonElement>();
    pending.Push(value);
    while (pending.Count != 0)
    {
        var current = pending.Pop();
        if (current.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in current.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw new Ice.BLException("JSON contains a duplicate property name.");
                pending.Push(property.Value);
            }
        }
        else if (current.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            foreach (var child in current.EnumerateArray()) pending.Push(child);
        }
    }
};

// Trust the type declared by the server Function, never a type name supplied in JSON.
Func<DataRow, Type> InputType = parameter =>
{
    var name = Convert.ToString(parameter["Type"]).Trim();
    var nullable = name.EndsWith("?", StringComparison.Ordinal);
    if (nullable) name = name.Substring(0, name.Length - 1);
    Type type = name == "System.Data.DataSet" ? typeof(DataSet) :
        name == "System.Data.DataTable" ? typeof(DataTable) : Type.GetType(name, false);
    if (type == null && !parameter.IsNull("TypeInfo") &&
        !String.IsNullOrWhiteSpace(Convert.ToString(parameter["TypeInfo"])))
    {
        var info = Newtonsoft.Json.Linq.JObject.Parse(Convert.ToString(parameter["TypeInfo"]));
        var assembly = Convert.ToString(info["assembly"]);
        if (!String.IsNullOrWhiteSpace(assembly)) type = Type.GetType(name + ", " + assembly, false);
    }
    if (type == null) throw new Ice.BLException("The declared input type cannot be loaded in this server context.");
    if (nullable) type = typeof(Nullable<>).MakeGenericType(type);
    return type;
};

try
{
    // Check before the signature lookup so a refused caller learns nothing about the target.
    RequireRestAccess();
    stage = "Validate";
    if (String.IsNullOrWhiteSpace(iLibrary) || String.IsNullOrWhiteSpace(iFunction))
        throw new Ice.BLException("Provide a library and a Function.");
    if (String.IsNullOrWhiteSpace(iArguments))
        throw new Ice.BLException(iNamed
            ? "Provide a JSON object; use {} for no arguments."
            : "Provide a JSON array; use [] for no arguments.");
    // Use the parser's representable depth range instead of a product-specific cap.
    // Argument conversion below is recursive, so extremely deep nesting can still exhaust
    // the server's call stack. Host memory and the native request pipeline also constrain workloads.
    using (var document = System.Text.Json.JsonDocument.Parse(iArguments, new System.Text.Json.JsonDocumentOptions { MaxDepth = Int32.MaxValue }))
    {
        var json = document.RootElement;
        var requiredKind = iNamed ? System.Text.Json.JsonValueKind.Object : System.Text.Json.JsonValueKind.Array;
        if (json.ValueKind != requiredKind)
            throw new Ice.BLException(iNamed ? "Named arguments must be a JSON object." : "Positional arguments must be a JSON array.");
        CheckProperties(json);
        // Read fresh metadata for this call so changed Function signatures are not cached.
        stage = "Lookup";
        var signature = ThisLib.ReadSignature(iLibrary, iFunction).Tables["Signature"];
        var inputs = signature.Rows.Cast<DataRow>()
            .Where(r => !Convert.ToBoolean(r["Response"]))
            .OrderBy(r => Convert.ToInt32(r["Order"]))
            .ToArray();
        var outputs = signature.Rows.Cast<DataRow>()
            .Where(r => Convert.ToBoolean(r["Response"]))
            .OrderBy(r => Convert.ToInt32(r["Order"]))
            .ToArray();
        stage = "Bind";
        var tokens = new System.Text.Json.JsonElement[inputs.Length];
        // Put both input styles into target parameter order before converting any values.
        if (iNamed)
        {
            var supplied = json.EnumerateObject().ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);
            var expected = new HashSet<string>(inputs.Select(r => Convert.ToString(r["Name"])), StringComparer.Ordinal);
            if (supplied.Keys.Any(name => !expected.Contains(name)))
                throw new Ice.BLException("Named arguments contain an unknown parameter. Use the exact target parameter names.");
            for (var i = 0; i < inputs.Length; i++)
            {
                var name = Convert.ToString(inputs[i]["Name"]);
                if (!supplied.TryGetValue(name, out tokens[i]))
                    throw new Ice.BLException("Missing argument '" + name + "'. Provide every declared input, including explicit nulls.");
            }
        }
        else
        {
            if (json.GetArrayLength() != inputs.Length)
                throw new Ice.BLException("Expected " + inputs.Length + " arguments but received " + json.GetArrayLength() + ".");
            for (var i = 0; i < inputs.Length; i++) tokens[i] = json[i];
        }
        var arguments = new object[inputs.Length];
        for (var i = 0; i < inputs.Length; i++)
        {
            try
            {
                var type = InputType(inputs[i]);
                if (tokens[i].ValueKind == System.Text.Json.JsonValueKind.Null &&
                    type.IsValueType && Nullable.GetUnderlyingType(type) == null)
                    throw new Ice.BLException("Null is not valid for this value type.");
                // Keep each original JSON value intact until its declared type is known.
                var settings = new Newtonsoft.Json.JsonSerializerSettings
                {
                    DateParseHandling = Newtonsoft.Json.DateParseHandling.None,
                    TypeNameHandling = Newtonsoft.Json.TypeNameHandling.None,
                    MetadataPropertyHandling = Newtonsoft.Json.MetadataPropertyHandling.Ignore,
                    MaxDepth = Int32.MaxValue,
                    Culture = System.Globalization.CultureInfo.InvariantCulture
                };
                arguments[i] = Newtonsoft.Json.JsonConvert.DeserializeObject(tokens[i].GetRawText(), type, settings);
            }
            catch (Exception)
            {
                // Converter messages can quote the supplied value, so report only the argument and its declared type.
                throw new Ice.BLException("Argument " + i + " ('" + Convert.ToString(inputs[i]["Name"]) + "') could not be converted to " + Convert.ToString(inputs[i]["Type"]) + ".");
            }
        }
        // Ask the dispatcher to return failures, then apply the caller's error mode at the end.
        stage = "Dispatch";
        var call = UseCall(() => ThisLib.Get("Return"));
        dispatched = true;
        var result = call.Run(iLibrary, iFunction, arguments);
        oDetails = result.Details;
        if (result.Success && result.Outputs.Length == outputs.Length)
        {
            // Give REST callers both the output position and its declared name.
            for (var i = 0; i < outputs.Length; i++)
                outputTable.Rows.Add(i, Convert.ToString(outputs[i]["Name"]), result.Outputs[i] ?? DBNull.Value);
            oSuccess = true;
        }
        else if (result.Success)
        {
            // The target ran. A changed signature must not trigger a second execution.
            Failure(oDetails, "Failed", "InvalidResponse", "The output count does not match the current Function signature. The call was not repeated.");
        }
    }
}
catch (Exception error)
{
    // Get repeats the access check. Access withdrawn between the two checks is still a refusal, not an unknown outcome.
    if (!dispatched && error.Message == RestRefusal) stage = "Access";
    var row = oDetails.Tables["Call"].Rows[0];
    row["Stage"] = stage;
    row["DispatchStarted"] = dispatched ? (object)DBNull.Value : false;
    var code = stage == "Access" ? "AccessDenied" :
        stage == "Lookup" ? "SignatureUnavailable" :
        stage == "Bind" ? "InvalidArgument" :
        stage == "Validate" ? "InvalidRequest" : "OutcomeUnknown";
    var message = error is System.Text.Json.JsonException
        ? "Arguments are not valid JSON."
        : error.Message;
    Failure(oDetails, dispatched ? "Unknown" : "NotStarted", code, message);
    outputTable.Clear();
    oSuccess = false;
}
watch.Stop();
oDetails.Tables["Call"].Rows[0]["ElapsedMilliseconds"] = watch.ElapsedMilliseconds;
if (!oSuccess && throwErrors) RaiseFailure(oDetails);

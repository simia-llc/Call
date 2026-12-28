// Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

// Get gives the caller two methods to reuse during this request.
// Both remember the chosen error mode; each call gets its own result and details.
// Delegates capture this request's host. Do not cache them across requests.
// include: shared/Details.cs
// include: shared/RestGate.cs
// Call and Packed start here, so this covers them too.
RequireRestAccess();
var throwErrors = ThrowErrors(iErrorMode);
// CallUBAQ exchange: the Request row carries the protocol version; the UBAQ marks the Details row acknowledged.
const string ProtocolVersion = "1";
const string Acknowledged = "1";

Func<string, string, object[], (bool Success, object[] Outputs, DataSet Details)> run = (library, function, arguments) =>
{
    var watch = System.Diagnostics.Stopwatch.StartNew();
    var details = NewDetails(library, function);
    var row = details.Tables["Call"].Rows[0];
    var outputs = Array.Empty<object>();
    var success = false;
    if (String.IsNullOrWhiteSpace(library) || String.IsNullOrWhiteSpace(function) || arguments == null)
    {
        Failure(details, "NotStarted", "InvalidRequest", "Provide a library, a Function and an argument array. Use an empty array for no arguments.");
    }
    else
    {
        row["Stage"] = "Dispatch";
        try
        {
            CallService<Ice.Contracts.DynamicQuerySvcContract>(service =>
            {
                // This extra object column carries the actual objects to the UBAQ. Nothing is JSON here.
                var parameters = new Ice.Tablesets.QueryExecutionTableset();
                parameters.ExecutionParameter.Columns.Add(IceColumn.Create("Value", typeof(object)));
                var request = (Ice.Tablesets.ExecutionParameterRow)parameters.ExecutionParameter.NewRow();
                request.ParameterID = "Request";
                request.ParameterValue = ProtocolVersion;
                request["Value"] = new object[] { library, function, arguments };
                parameters.ExecutionParameter.Add(request);
                // Reserve a place for outputs, even when the target returns nothing.
                var result = (Ice.Tablesets.ExecutionParameterRow)parameters.ExecutionParameter.NewRow();
                result.ParameterID = "Result";
                result.ParameterValue = "";
                result["Value"] = Array.Empty<object>();
                parameters.ExecutionParameter.Add(result);
                // Share one details object so the UBAQ can tell us how the call ended.
                var status = (Ice.Tablesets.ExecutionParameterRow)parameters.ExecutionParameter.NewRow();
                status.ParameterID = "Details";
                status.ParameterValue = "";
                status["Value"] = details;
                parameters.ExecutionParameter.Add(status);

                // Execute once. A returned query is not enough: the UBAQ must acknowledge the call.
                // Check the original details object so a replacement cannot fake completion.
                service.ExecuteByID("CallUBAQ", parameters);
                var state = Convert.ToString(row["Status"]);
                if (status.ParameterValue != Acknowledged || !ReferenceEquals(status["Value"], details) ||
                    (state != "Succeeded" && state != "Failed"))
                {
                    row["DispatchStarted"] = DBNull.Value;
                    Failure(details, "Unknown", "BridgeUnavailable", "The Call query did not return a complete response. The call was not repeated.");
                }
                else if (state == "Succeeded" && result["Value"] is object[] values)
                {
                    outputs = values;
                    success = true;
                }
                else if (state == "Succeeded")
                {
                    Failure(details, "Unknown", "OutcomeUnknown", "The Call query returned an invalid output array. The call was not repeated.");
                }
            });
        }
        catch (Exception error)
        {
            // The target may already have done its work. Do not automatically call it again.
            row["DispatchStarted"] = DBNull.Value;
            Failure(details, "Unknown", "OutcomeUnknown", "The Call query did not finish normally: " + error.Message + " Check the target before repeating this call.");
            // The service can fail after the query returned outputs; that result must not count as success.
            success = false;
            outputs = Array.Empty<object>();
        }
    }
    watch.Stop();
    row["ElapsedMilliseconds"] = watch.ElapsedMilliseconds;
    if (!success && throwErrors) RaiseFailure(details);
    return (success, outputs, details);
};

Func<string, string, object, (bool Success, object[] Outputs, DataSet Details)> packed = (library, function, value) =>
{
    // Bare null means no inputs. To pass one null input, use new object[] { null }.
    if (value == null) return run(library, function, Array.Empty<object>());
    if (value is object[] array) return run(library, function, array);
    if (value is System.Runtime.CompilerServices.ITuple tuple)
    {
        var arguments = new object[tuple.Length];
        for (var i = 0; i < arguments.Length; i++) arguments[i] = tuple[i];
        return run(library, function, arguments);
    }
    return run(library, function, new object[] { value });
};

// A DataSet can carry these delegates between server Functions during this request.
// UseCall reads this table and checks that its version and delegate types match.
oMethods = new DataSet("CallMethods");
var methods = oMethods.Tables.Add("Methods");
methods.Columns.Add("Version", typeof(int));
methods.Columns.Add("Run", typeof(object));
methods.Columns.Add("Packed", typeof(object));
methods.Rows.Add(1, run, packed);

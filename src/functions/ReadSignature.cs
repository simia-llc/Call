// Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

// Read the target input and output definitions with an unsaved, in-memory BAQ.
// Status is metadata, not an access check. A sensitive Function needs its own authorization check.
var query = Newtonsoft.Json.JsonConvert.DeserializeObject<Ice.Tablesets.DynamicQueryTableset>(@"__SIGNATURE_QUERY__");
// The stored query carries a placeholder company; every table must run in the caller's company.
// Each table has its own row type, so the typed Company property is set table by table.
foreach (var row in query.DynamicQuery) row.Company = Session.CompanyID;
foreach (var row in query.QuerySubQuery) row.Company = Session.CompanyID;
foreach (var row in query.QueryTable) row.Company = Session.CompanyID;
foreach (var row in query.QueryField) row.Company = Session.CompanyID;
foreach (var row in query.QueryRelation) row.Company = Session.CompanyID;
foreach (var row in query.QueryRelationField) row.Company = Session.CompanyID;
foreach (var row in query.QueryWhereItem) row.Company = Session.CompanyID;
foreach (var row in query.QueryParameter) row.Company = Session.CompanyID;
foreach (var row in query.QueryCtrl) row.Company = Session.CompanyID;
// Bind names as query parameters. Never build SQL from the caller's text.
var parameters = new Ice.Tablesets.QueryExecutionTableset();
foreach (var value in new[] { ("Library", iLibrary), ("Function", iFunction), ("Company", Session.CompanyID) })
{
    var parameter = (Ice.Tablesets.ExecutionParameterRow)parameters.ExecutionParameter.NewRow();
    parameter.ParameterID = value.Item1;
    parameter.ParameterValue = value.Item2;
    parameter.ValueType = "nvarchar";
    parameter.IsEmpty = false;
    parameters.ExecutionParameter.Add(parameter);
}
DataSet found = null;
CallService<Ice.Contracts.DynamicQuerySvcContract>(service => found = service.Execute(query, parameters));
var rows = found == null ? null : found.Tables["Results"];
if (rows == null || rows.Rows.Count == 0)
    throw new Ice.BLException("The requested Function metadata is unavailable to this session.");
foreach (var name in new[] { "Library", "Function", "Response", "ParameterID", "Name", "Order", "Type", "TypeInfo", "Optional" })
    if (!rows.Columns.Contains(name)) throw new Ice.BLException("The signature query returned an incomplete result.");
// Keep input and output order separate. Duplicate names or positions would make binding ambiguous.
oSignature = new DataSet("CallSignature");
var signature = rows.Clone();
signature.TableName = "Signature";
oSignature.Tables.Add(signature);
var ids = new HashSet<string>(StringComparer.Ordinal);
var orders = new HashSet<string>(StringComparer.Ordinal);
var names = new HashSet<string>(StringComparer.Ordinal);
foreach (DataRow row in rows.Rows)
{
    if (!String.Equals(Convert.ToString(row["Library"]), iLibrary, StringComparison.OrdinalIgnoreCase) ||
        !String.Equals(Convert.ToString(row["Function"]), iFunction, StringComparison.OrdinalIgnoreCase))
        throw new Ice.BLException("The signature query returned a different Function.");
    // A Function with no parameters still has a row from the outer join. Keep the Function, skip that empty parameter.
    if (row.IsNull("ParameterID")) continue;
    var direction = Convert.ToBoolean(row["Response"]) ? "out:" : "in:";
    if (!ids.Add(direction + Convert.ToString(row["ParameterID"])) ||
        !orders.Add(direction + Convert.ToString(row["Order"])) ||
        !names.Add(direction + Convert.ToString(row["Name"])))
        throw new Ice.BLException("The Function signature contains duplicate parameters.");
    signature.ImportRow(row);
}

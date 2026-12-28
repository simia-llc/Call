// Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

// Each call gets one small record explaining what happened. Do not put input/output objects here.
Func<string, string, DataSet> NewDetails = (library, function) =>
{
    var details = new DataSet("CallDetails");
    var table = details.Tables.Add("Call");
    table.Columns.Add("Id", typeof(string));
    table.Columns.Add("Library", typeof(string));
    table.Columns.Add("Function", typeof(string));
    table.Columns.Add("Stage", typeof(string));
    table.Columns.Add("Status", typeof(string));
    table.Columns.Add("DispatchStarted", typeof(bool));
    table.Columns.Add("ElapsedMilliseconds", typeof(long));
    table.Columns.Add("ErrorCode", typeof(string));
    table.Columns.Add("Message", typeof(string));
    table.Rows.Add(Guid.NewGuid().ToString("N"), library ?? "", function ?? "", "Validate", "NotStarted", false, 0L, "", "");
    return details;
};

Action<DataSet, string, string, string> Failure = (details, status, code, message) =>
{
    var row = details.Tables["Call"].Rows[0];
    row["Status"] = status;
    row["ErrorCode"] = code;
    row["Message"] = message;
};

// Require an explicit choice so a typo cannot silently change error handling.
Func<string, bool> ThrowErrors = mode =>
{
    if (mode == "Throw") return true;
    if (mode == "Return") return false;
    throw new Ice.BLException("Error mode must be Throw or Return.");
};

// Include the call ID in the message so a caller can match the exception to its details.
// Exception.Data is useful inside the server, but is not promised to survive REST.
Action<DataSet> RaiseFailure = details =>
{
    var row = details.Tables["Call"].Rows[0];
    var error = new Ice.BLException(Convert.ToString(row["ErrorCode"]) + ": " + Convert.ToString(row["Message"]) + " [Call " + Convert.ToString(row["Id"]) + "]");
    error.Data["CallDetails"] = details;
    throw error;
};

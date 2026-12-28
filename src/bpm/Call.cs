// Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

// This UBAQ is the small bridge that can call a Function chosen at runtime.
// Request holds the target and real inputs. Result holds its outputs. Details records the outcome.
// Require exactly one of each row so we never guess which request to execute.
// The Request row carries the protocol version; the Details row is marked acknowledged when the call ends.
const string ProtocolVersion = "1";
const string Acknowledged = "1";
var requests = executionParams.ExecutionParameter.Where(r => r.ParameterID == "Request").ToArray();
var results = executionParams.ExecutionParameter.Where(r => r.ParameterID == "Result").ToArray();
var records = executionParams.ExecutionParameter.Where(r => r.ParameterID == "Details").ToArray();
if (requests.Length != 1 || results.Length != 1 || records.Length != 1)
    throw new Ice.BLException("Call requires exactly one Request, Result and Details row.");
var request = requests[0];
var result = results[0];
var record = records[0];
var details = record["Value"] as System.Data.DataSet;
if (request.ParameterValue != ProtocolVersion || details == null || !details.Tables.Contains("Call") || details.Tables["Call"].Rows.Count != 1)
    throw new Ice.BLException("Call requires protocol 1 and one diagnostic record.");
var row = details.Tables["Call"].Rows[0];
result["Value"] = Array.Empty<object>();
row["DispatchStarted"] = false;
try
{
    var payload = request["Value"] as object[];
    if (payload == null || payload.Length != 3)
        throw new Ice.BLException("Call requires a library, a Function and an argument array.");
    // Use ordinary casts here because older UBAQ hosts compile with C# 6.
    var library = payload[0] as string;
    var function = payload[1] as string;
    var arguments = payload[2] as object[];
    if (String.IsNullOrWhiteSpace(library) || String.IsNullOrWhiteSpace(function) || arguments == null)
        throw new Ice.BLException("Call requires a library, a Function and an argument array.");
    // This is the only target invocation. Preserve native access-rule enforcement.
    row["DispatchStarted"] = true;
    result["Value"] = InvokeFunction(library, function, arguments) ?? Array.Empty<object>();
    row["Status"] = "Succeeded";
    row["ErrorCode"] = "";
    row["Message"] = "";
}
catch (Exception error)
{
    row["Status"] = "Failed";
    row["ErrorCode"] = (bool)row["DispatchStarted"] ? "TargetFailed" : "InvalidRequest";
    // Preserve the target's explanation without adding its stack trace or copying inputs.
    row["Message"] = error.Message;
}
finally
{
    // Acknowledge both success and failure. Empty outputs alone cannot prove the call finished.
    record.ParameterValue = Acknowledged;
}

# Call transport contract 1

This reference describes the data exchanged inside Call. For a first example, start with [Learn Call](LEARN-CALL.md).

`CallLib.Get` is for server code calling through a CallLib library reference only. It must stay public: a private Function cannot be called through a library reference from another library.

Do not call Get over REST. Its result DataSet contains typed `Run` and `Packed` delegates that capture the request host. These delegates do not serialize to JSON: serialization encounters a self-referencing loop, and the server returns HTTP 500. REST callers use `CallLib.Rest` with an ordered JSON array or `CallLib.RestNamed` with a named JSON object. In both cases, put that JSON in the `iArguments` string.

`Get` returns a DataSet with one `Methods` table and one row. `Version` is 1. `Run` and `Packed` hold typed .NET delegates returning `(bool Success, object[] Outputs, DataSet Details)`. The UseCall helper checks the row count, version and method types before giving those methods to your code.

The UBAQ receives a QueryExecutionTableset. Call adds a `Value` column that can hold real objects, then supplies exactly one of each row:

| Row | ParameterValue | Value |
|---|---|---|
| Request | `1` | `[library, function, object[] arguments]` |
| Result | empty | Initialized empty `object[]`, replaced on success |
| Details | empty on entry, `1` on completion | Per-call diagnostic DataSet |

The library creates the diagnostic record before calling DynamicQuery. The BPM records dispatch entry, calls the native platform method once, fills the result/status and acknowledges completion. The library requires matching acknowledgement, the same diagnostic object and a terminal Succeeded/Failed status. No acknowledgement means Unknown. An empty result alone never proves completion.

The native BPM uses the platform's inherited `InvokeFunction` method. This is an Epicor API name, not an additional Call entry point.

Details contains one `Call` row:

`Id`, `Library`, `Function`, `Stage`, `Status`, `DispatchStarted`, `ElapsedMilliseconds`, `ErrorCode`, `Message`.

Statuses are NotStarted, Succeeded, Failed and Unknown. DispatchStarted permits null when transport failure prevents a reliable observation. True indicates entry into native invocation. It does not prove that the target body began or committed.

Target exceptions keep their complete message with a TargetFailed classification. Transport failure remains OutcomeUnknown. Return mode reports the record. Throw mode raises a business exception with a correlation ID. Exception Data may provide local diagnostic data. HTTP serialization does not guarantee that data.

The REST binder keeps each JSON element's original representation until the declared type is known. Its only type-resolution inputs come from server signature metadata. JSON type-activation directives are ignored. Reflection is limited to declared-type resolution and nullable type construction. It is not used to invoke arbitrary members.

The signature query joins the library, Function, company mapping and an outer-joined signature table. All supplied identifiers are native query parameters. It is read-only and unsaved, with no signature row cap or status exclusion predicates. Library/function/signature and current-company mapping joins preserve missing children. The company parameter belongs to the mapping JOIN, so missing or disallowed mappings remain visible as status. The native dispatcher remains the final execution authority.

UseCall is a delegate variable. Paste it at the top of the Function body, before the calling code.

Epicor is a trademark or registered trademark of Epicor Software Corporation registered in the United States and other countries. Kinetic is a brand of Epicor Software Corporation. Simia is independent and not affiliated with Epicor.

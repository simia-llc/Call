# Learn Call

Call lets you choose which Epicor Kinetic Function to run while your code is running. You provide the library name, Function name, inputs and error mode. Call runs that Function and gives you its outputs.

There are two ways in. Server code passes real objects. A REST client sends JSON. Both use the same error choices.

## Make your first server call

Add a Function-library reference to `CallLib` in the library that contains your code. The examples below use an imaginary `Pricing.Calculate` Function. It accepts a String part number and a Decimal quantity, and returns a Decimal price. Replace those names and types with your real Function's signature.

```csharp
var (success, outputs, details) = EfxLib.CallLib.Call("Pricing", "Calculate", new object[] { "PART-123", 10m }, "Throw");
decimal price = (decimal)outputs[0];
```

Read the call from left to right: library, Function, inputs, error mode. `10m` is a C# Decimal. Use the types the target Function declares. The server path does not convert JSON or guess your types.

The input array follows the target's input order. The output array follows its output order. `outputs[0]` means its first output, not a special Call value. Cast each output to the type that target declares.

`Throw` raises an Epicor business exception on failure. If the call returns normally, its outputs are ready to use.

## Handle a failure yourself

Choose `Return` when your code needs to decide what to do next.

```csharp
var (success, outputs, details) = EfxLib.CallLib.Call("Pricing", "Calculate", new object[] { "PART-123", 10m }, "Return");
if (!success)
{
    string message = Convert.ToString(details.Tables["Call"].Rows[0]["Message"]);
    // Show or record the message as appropriate for your application.
    return;
}

decimal price = (decimal)outputs[0];
```

Check success before reading outputs. A failed call is not a promise that the target changed nothing. For example, it may have done some work before throwing. Call never repeats the operation automatically.

## Pass real objects

Put the object into the input array just like a string or number.

```csharp
var (success, outputs, details) = EfxLib.CallLib.Call("MyLibrary", "Process", new object[] { myTableset }, "Throw");
```

The target must declare the matching tableset type. Call passes the actual server object. It does not turn it into JSON. The target receives the original object reference for both DataSet and tableset inputs.

| What the target expects | Inputs to pass |
|---|---|
| No inputs | `Array.Empty<object>()` |
| One null input | `new object[] { null }` |
| One array input | `new object[] { myArray }` |
| Two inputs | `new object[] { first, second }` |

That outer array is the list of arguments. When one argument is itself an array, keep the outer array so Call can tell the two apart.

## Reuse the caller

`CallLib.Get` is for server code calling through a CallLib library reference only. It must stay public: a private Function cannot be called through a library reference from another library.

Do not call Get over REST. Its result DataSet contains typed `Run` and `Packed` delegates that capture the request host. These delegates do not serialize to JSON: serialization encounters a self-referencing loop, and the server returns HTTP 500. REST callers use `CallLib.Rest` with an ordered JSON array or `CallLib.RestNamed` with a named JSON object. In both cases, put that JSON in the `iArguments` string.

When you make several calls in one request, acquire the calling methods once. Paste [UseCall.cs](../assets/UseCall.cs) at the top of the Function body, before the calling code. It is a delegate variable, not another installed Function.

```csharp
var call = UseCall(() => EfxLib.CallLib.Get("Throw"));
var first = call.Run("Pricing", "Calculate", new object[] { "PART-123", 10m });
var second = call.Run("Pricing", "Calculate", new object[] { "PART-456", 25m });
decimal firstPrice = (decimal)first.Outputs[0];
decimal secondPrice = (decimal)second.Outputs[0];
```

`Get` returns a DataSet carrying the methods. `UseCall` checks it and gives you `Run` and `Packed`. Their result fields are `Success`, `Outputs` and `Details`. The methods remember the error mode chosen at acquisition. Keep them within the current server request. Do not save them in a cache or send them through REST.

## Use a scalar or tuple

`Packed` saves you from writing an argument array for simple calls.

```csharp
var result = call.Packed("Pricing", "Calculate", ("PART-123", 10m));
var (success, outputs, details) = EfxLib.CallLib.Packed("Pricing", "Calculate", ("PART-123", 10m), "Throw");
```

A scalar becomes one input. A tuple becomes its ordered inputs. An object array is already an input list. Bare `null` means no inputs in Packed. Use `new object[] { null }` for one null input. Wrap an array or tuple in an outer object array if the target needs it as one object.

## Call through REST

Over REST, only Security Managers and users allowed by security code CALLREST can use Call. Other users are refused and the target does not run: Rest and RestNamed return ErrorCode `AccessDenied` in Return mode and raise a business error in Throw mode. The [SDK guide](contract.md) explains the setup. A new CALLREST code allows everyone until it is restricted.

Send an authenticated POST to the usual Kinetic Function endpoint, with `CallLib` as the library and `Rest` as the Function:

```text
{server}/api/v2/efx/{company}/CallLib/Rest
```

For our Pricing example:

```json
{
  "iLibrary": "Pricing",
  "iFunction": "Calculate",
  "iArguments": "[\"PART-123\",10]",
  "iErrorMode": "Return"
}
```

`iArguments` is a string containing JSON. The outer request is the normal Kinetic Function request. Call looks up the target signature and converts each JSON value to its declared type before calling it.

To name the inputs instead, use the `CallLib/RestNamed` endpoint. If the target declares `iPartNum` and `iQuantity`, send:

```json
{
  "iLibrary": "Pricing",
  "iFunction": "Calculate",
  "iArguments": "{\"iQuantity\":10,\"iPartNum\":\"PART-123\"}",
  "iErrorMode": "Return"
}
```

Names must match exactly, including case. Their order in the JSON object does not matter. Supply every declared input. Optional metadata does not currently supply defaults. Use `[]` for no positional inputs or `{}` for no named inputs.

The REST result has `oSuccess`, `oOutputs.Outputs` and `oDetails.Call`. Each output row has `Index`, `Name` and `Value`. With Return mode, HTTP 200 means the request reached the Function. Check `oSuccess` to find out whether the target succeeded. With Throw mode, Call raises an Epicor business fault. Authentication can fail before Call runs.

Call adds no argument-size, input-count or small nesting cap. Server resources still apply, and very deep nesting can exhaust the server process stack during conversion. Section 11 of the [SDK guide](contract.md) has the details. Call does not filter targets, and native invocation also runs private Functions and Functions in unpublished libraries. A sensitive Function needs its own authorization check. Use serializable output types. Do not send delegates or arbitrary server object graphs through REST.

## Read the details

There is one row in `details.Tables["Call"]` on the server, or `oDetails.Call` over REST.

| Field | What it tells you |
|---|---|
| `Id` | A unique ID for this attempt |
| `Library`, `Function` | The requested target |
| `Stage` | Where Call was working: `Access`, `Validate`, `Lookup`, `Bind` or `Dispatch` |
| `Status` | NotStarted, Succeeded, Failed or Unknown |
| `DispatchStarted` | Whether native invocation was entered. Null means uncertain |
| `ElapsedMilliseconds` | Time spent on this attempt |
| `ErrorCode`, `Message` | A short explanation of a failure |

`Unknown` means Call cannot tell you the complete outcome. Check the target's state before deciding to run it again. `DispatchStarted=true` does not prove the target body began or committed. The record deliberately avoids copying input/output objects and stack traces, though a target's own error message may contain application information.

For installation, read [INSTALL.md](installation.md). See [the SDK](contract.md) for the complete API and host constraints.

Epicor is a trademark or registered trademark of Epicor Software Corporation registered in the United States and other countries. Kinetic is a brand of Epicor Software Corporation. Simia is independent and not affiliated with Epicor.

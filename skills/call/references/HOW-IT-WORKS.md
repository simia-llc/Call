# How Call works

`CallLib.Get` is for server code calling through a CallLib library reference only. It must stay public: a private Function cannot be called through a library reference from another library.

Do not call Get over REST. Its result DataSet contains typed `Run` and `Packed` delegates that capture the request host. These delegates do not serialize to JSON: serialization encounters a self-referencing loop, and the server returns HTTP 500. REST callers use `CallLib.Rest` with an ordered JSON array or `CallLib.RestNamed` with a named JSON object. In both cases, put that JSON in the `iArguments` string.

The public Functions are small entry points. Three components do most of the work:

- Get creates the reusable caller.
- The UBAQ invokes the target.
- RestCore converts JSON into the declared input types.

## Follow a server call

1. `Call` asks `Get` for a caller using the chosen error mode.
2. `UseCall` reads the returned DataSet and checks its version and method types.
3. `Run` creates a fresh details record and three query-parameter rows: Request, Result and Details.
4. The `CallUBAQ` UBAQ receives those rows. Their extra `Value` column can hold real objects.
5. Its BPM calls the requested Function once, places the outputs in Result, records the outcome and marks Details complete.
6. `Run` checks that completion mark. It returns the result or throws, according to the selected mode.

The UBAQ is needed because its BPM can invoke an Epicor Kinetic Function by names known only at runtime. The inherited platform method is named `InvokeFunction`. That is a required Epicor implementation detail, not another public Call API.

The completion mark matters. A target can legitimately return zero outputs. An empty output array therefore cannot tell us whether the target ran. The explicit acknowledgement prevents a missing or inactive bridge from looking like success.

## Follow a REST call

`Rest` and `RestNamed` both enter `RestCore`. It first checks that the user can use Call over REST: a Security Manager, or a user allowed by security code CALLREST. Then it checks the JSON, reads the target's signature, puts inputs in target order and converts them to the declared types. It then uses the same caller as server code.

`ReadSignature` builds an unsaved in-memory BAQ from `src/queries/Signature.json`. It supplies the library, Function and company as parameters. No saved metadata BAQ or helper Function library is required. The saved `CallUBAQ` UBAQ is a separate component: it performs the dispatch.

JSON values stay in their original form until their target type is known. This keeps a date-looking string from becoming a date and avoids converting Decimal input through Double first. Type names come from server metadata. JSON cannot choose an arbitrary CLR type.

After execution, RestCore puts outputs into rows with a position, name and value. It uses Return internally so it can finish the details before applying the REST caller's selected error mode.

## Find the code

| File | Responsibility |
|---|---|
| `src/functions/Call.cs` | One call with an argument array |
| `src/functions/Packed.cs` | One call with a scalar, tuple or argument array |
| `src/functions/Get.cs` | Reusable methods, real-object query exchange and completion checks |
| `src/functions/Rest.cs`, `RestNamed.cs` | Choose positional or named JSON |
| `src/functions/RestCore.cs` | JSON validation, type conversion and REST output rows |
| `src/shared/RestGate.cs` | Check of who can use Call over REST |
| `src/functions/ReadSignature.cs` | Read fresh target metadata |
| `src/shared/UseCall.cs` | Read and check Get's method DataSet |
| `src/shared/Details.cs` | Create failure details and apply the error mode |
| `src/bpm/Call.cs` | The UBAQ's one target invocation |
| `tools/build.py` | Build native packages from maintained source |

The build expands `// include:` lines and embeds the query definition. Edit source files, not the generated EFXJ or BAQ. After installing a rebuilt package, check its calls in the receiving host.

Keep normal calls on one line when readable. Use spaces and blank lines to separate steps. Wrap long conditions or type declarations when they are easier to follow that way. Comments should explain a non-obvious step rather than repeat the next line of code.

See [the transport reference](TRANSPORT.md) for the exact row layout and [the AI guide](integration.md) for integration and maintenance rules.

UseCall is a delegate variable. Paste it at the top of the Function body, before the calling code.

Epicor is a trademark or registered trademark of Epicor Software Corporation registered in the United States and other countries. Kinetic is a brand of Epicor Software Corporation. Simia is independent and not affiliated with Epicor.

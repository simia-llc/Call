---
name: call
description: Integrate, explain, review, or install Call, the dynamic Function dispatch product. Use for CallLib server calls, reusable delegates, packed arguments, REST binding, and matching CallLib/CallUBAQ packages. Do not use for unrelated function calls.
license: Apache-2.0
---

# Call

Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

Call runs an Epicor Kinetic Function selected by library and Function names at runtime. Server callers pass real objects. REST callers send JSON.

Call is the product. CallLib is the Function library. CallUBAQ is the dispatch BAQ.

## Select the guidance

- For consumer code, explanations, or debugging, read [integration](references/integration.md).
- For every public signature, binding rule, diagnostic field, and error code, read [API reference](references/contract.md).
- For package selection and installation, read [installation](references/installation.md).
- For a complete reusable server consumer, copy [UseCall.cs](assets/UseCall.cs) at the top of the Function body, before the calling code.

Call version 1.1.0; methods contract 1. The manifest binds this skill to the exact native package hashes in its release.

The bundle contains the maintained helper source. The [manifest](manifest.json) records the packaged resource hashes.

This skill includes its consumer helper and reference guides.

Do not infer installed state from this skill. Inspect the authorized target when its current state matters.

## Establish the contract

Determine the caller location, target names, declared inputs, declared outputs, and error policy before generating runnable code.

Reuse known facts. Ask for missing signature facts when they affect correctness. Otherwise provide an explicitly illustrative template.

Never invent an output cast, an installed target, or a default argument. A successful target can have zero outputs.

## Select the public API

| Need | API |
|---|---|
| One server call | EfxLib.CallLib.Call |
| Repeated server calls through a library reference; not REST | Get with UseCall, then Run or Packed |
| Scalar or tuple convenience | EfxLib.CallLib.Packed |
| Positional REST inputs | CallLib.Rest |
| Named REST inputs | CallLib.RestNamed |

Add a native Function-library reference to CallLib for server consumers. Use only the five public entry points above.

This example assumes an illustrative Pricing.Calculate target with String and Decimal inputs:

```csharp
var (success, outputs, details) = EfxLib.CallLib.Call("Pricing", "Calculate", new object[] { "PART-123", 10m }, "Throw");
```

Explain the argument order and error policy. Cast outputs only after establishing their declared types.

## Preserve the contract

`CallLib.Get` is for server code calling through a CallLib library reference only. It must stay public: a private Function cannot be called through a library reference from another library.

Do not call Get over REST. Its result DataSet contains typed `Run` and `Packed` delegates that capture the request host. These delegates do not serialize to JSON: serialization encounters a self-referencing loop, and the server returns HTTP 500. REST callers use `CallLib.Rest` with an ordered JSON array or `CallLib.RestNamed` with a named JSON object. In both cases, put that JSON in the `iArguments` string.

- Call and Run require a non-null Object[] in target input order.
- Use `Array.Empty<object>()` for zero inputs and `new object[] { null }` for one null input.
- Wrap an array or tuple in an outer Object[] when it is one input.
- Packed expands Object[] and ITuple inputs. Packed's bare null means zero inputs.
- Keep actual server objects intact. Do not convert them through JSON for server calls.
- Get delegates capture the current request. Do not retain them across requests or send them through REST.
- UseCall is a supplied delegate variable, not a Kinetic built-in.
- Direct outputs are oSuccess, oOutputs, and oDetails. Acquired delegates return Success, Outputs, and Details.
- Choose exactly Throw or Return. In Return mode, check success before reading outputs.
- Failure does not establish rollback. Unknown or a missing response requires target-state reconciliation before another attempt.
- REST iArguments is a JSON string inside the outer request. Supply every declared input with exact names or positional order.
- Check oSuccess even with HTTP 200. Authentication and transport errors can occur outside Call.
- Call is not an access control. Over REST, only Security Managers and users allowed by security code CALLREST may use it; server code is not checked. A caller who may use Call can run any Function through it, including private Functions and unpublished libraries. A sensitive Function needs its own authorization check.

The integration reference explains these rules with complete examples and corrections.

## Select packages accurately

Select a lane explicitly from the verified destination version. Keep CallLib and CallUBAQ from the same lane with their manifest and legal files.

The maintained lanes are 4.3.200, 5.1.100, and 5.2.100. These are native package versions, not inferred marketing releases.

Check the installed package pair and consumer route in the receiving host.

Do not invent workload caps or claim unlimited host capacity. Native resource and serialization constraints still apply.

This skill does not authorize deployment, publication, or business operations. Continue only within the user's actual scope.

## Teach clearly

Present the smallest complete example first. Explain why each contract choice matters.

Use plain technical English. Separate observed facts, illustrative values, assumptions, and unverified behavior.

Keep the supplied copyright and license notices with the skill.

Epicor is a trademark or registered trademark of Epicor Software Corporation registered in the United States and other countries. Kinetic is a brand of Epicor Software Corporation. Simia is independent and not affiliated with Epicor.

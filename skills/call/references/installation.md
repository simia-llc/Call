# Call installation guidance for AI assistants

Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

## Select the package pair

Use CallLib.efxj and CallUBAQ.baq from the same version folder. Match the destination's native Epicor Kinetic software package version: 4.3.200 for Kinetic 2024.2, 5.1.100 for Kinetic 2025.2, or 5.2.100 for Kinetic 2026.100.

These numbers are package versions, not marketing release names. Keep the manifest and legal files with each pair.

The packages contain sample company CALLDEMO and owner CALLOWNER. Do not edit or repackage the files before installing them.

CALLDEMO is an example, not a required company. Do not create that company merely to install Call.

## Install with Simia Setup (recommended)

Install the shipped packages as they are, through Simia Setup. This is the recommended route. Simia Setup imports CallUBAQ and then CallLib, compiles the directive, sets the receiving company and owner, publishes CallLib, and reads the installation back.

Simia Setup changes no security settings, so it does not create security code CALLREST. While the code does not exist, only Security Managers can use Call over REST. A new code allows everyone, so restrict it as soon as you create it. Review access as in steps 6 and 7 of the manual import, then check the consumer route.

## Import by hand (alternative)

To install without Simia Setup, import the packages with the native host's own import facilities and follow these steps.

## Before import

1. Select the authorized destination company. Use a non-production destination for initial acceptance.
2. Inspect existing CallLib and CallUBAQ identities. Export both before an authorized update.
3. Stop if either name belongs to an unrelated artifact. Do not overwrite it.
4. Check that native DynamicQuery, Newtonsoft.Json, and System.Text.Json are available.

Call has no custom Function-library dependency. It does not use the EFX business object or a Designer service at runtime.

## Import and configure

1. Import CallUBAQ.baq as CallUBAQ in BAQ Designer. Check the import log and the base GetList directive named CallUBAQ.
2. Compile or regenerate that directive through the native BPM facilities. Check for compiler errors and check its current state.
3. Import CallLib.efxj as CallLib through the native Function import facility. Run native validation on all seven Functions.
4. Check the company, library owner, and BAQ author. Change the owner and author to the appropriate local account.
5. Add the real company to CallLib's allowed company mappings. Remove CALLDEMO if that mapping remains.
6. Configure Function-library access, BAQ access, and API-key access scopes for the intended callers. Check that each sensitive target Function has its own authorization check; Call does not add one. For ordinary users who need Call over REST, set up security code CALLREST as described in [Who can use Call over REST](contract.md#who-can-use-call-over-rest).
7. Review the shared BAQ setting and BAQDEFAULT security code against local policy.
8. Check that CallLib is published. The supplied library imports as published, including over an installed copy.
9. Read back the installed signatures, references, code, and directive. Check the matching package pair.

The public Functions are Get, Call, Packed, Rest, and RestNamed. The other two Functions are implementation details, not consumer entry points.

`CallLib.Get` is for server code calling through a CallLib library reference only. It must stay public: a private Function cannot be called through a library reference from another library.

Do not call Get over REST. Its result DataSet contains typed `Run` and `Packed` delegates that capture the request host. These delegates do not serialize to JSON: serialization encounters a self-referencing loop, and the server returns HTTP 500. REST callers use `CallLib.Rest` with an ordered JSON array or `CallLib.RestNamed` with a named JSON object. In both cases, put that JSON in the `iArguments` string.

Check the receiving company on both the library and BAQ after import. Replace CALLOWNER with the appropriate local owner and author.

Replace the sample company mapping with your receiving company before execution.

Recipients must check these settings even when import succeeds. If the packaged owner does not exist locally, select a valid local owner.

Compile the BAQ directive after import. Check its enabled and current states. Setting a status field is not compilation.

Do not accept a successful BAQ import message as proof that the directive exists. Check the directive and execute a harmless known target.

The readback must include the actual query definition and diagram payload, not only the BPM directive. Check the query identity/company, updatable settings, result schema, diagram-row linkage and GetList business-object binding. Check that the workflow still connects its custom code to the start node with the expected execution settings. Native row IDs, revision stamps, diagram layout and locally selected ownership/security settings can legitimately differ from the supplied package.

## Check the consumer route

1. Add a native reference to CallLib in a server consumer library.
2. Execute a harmless target with a known signature and expected output.
3. Check Return and Throw behavior with a controlled failure.
4. For REST, check authentication, company context, oSuccess, output types, and serialization.
5. For Decimal-sensitive consumers, check raw HTTP response text with a decimal-preserving client.
6. Repeat the relevant checks with the intended caller's permissions.

Call runs the target as the signed-in user, in that user's company. It does not check whether that user should run the target, and neither does native InvokeFunction: it also runs private Functions and Functions in unpublished libraries. A caller who may use Call can therefore run any Function through it. A sensitive Function needs its own authorization check in its own code.

If an outcome is uncertain, inspect the target's state before another attempt. Call does not automatically retry or guarantee rollback.

## Later updates

Simia Setup updates an installed pair the same way it installs one. To update by hand:

1. Export the installed pair.
2. Import the matching replacement pair.
3. Check ownership and security.
4. Compile the library and directive.
5. Check the consumer route.

### Update from 1.0.0

Version 1.1.0 changes who can use Call over REST. In 1.0.0, every signed-in user who could reach CallLib could use it.

- Security Managers: no change.
- Functions, BPMs and scheduled Functions that use CallLib through a library reference: no change and no setup.
- Every other user who sends REST requests to CallLib is refused until security code CALLREST allows that user. This includes the user that an integration signs in as.

Before you update, list the integrations and scripts that call CallLib over REST as an ordinary user. Then set up CALLREST as described in [Who can use Call over REST](contract.md#who-can-use-call-over-rest). Restrict the code as soon as you create it: a new code allows everyone.

The Function signatures and methods contract 1 are unchanged. REST details can now contain Stage `Access` and ErrorCode `AccessDenied`. CallUBAQ is unchanged from 1.0.0.

Keep the final license and its required notices with redistributed copies.

## 2024.2 lane

Check advanced BAQ and BPM maintenance rights before native compilation.

Epicor is a trademark or registered trademark of Epicor Software Corporation registered in the United States and other countries. Kinetic is a brand of Epicor Software Corporation. Simia is independent and not affiliated with Epicor.

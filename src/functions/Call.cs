// Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

// Make one call. Get supplies the same calling method used by repeat callers.
// include: shared/UseCall.cs
var call = UseCall(() => ThisLib.Get(iErrorMode));
var result = call.Run(iLibrary, iFunction, iArguments);
// Return the outcome, values and explanation to the calling Function.
oSuccess = result.Success;
oOutputs = result.Outputs;
oDetails = result.Details;

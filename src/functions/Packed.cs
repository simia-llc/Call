// Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

// Accept a scalar or tuple, then use the same dispatcher as an argument-array call.
// include: shared/UseCall.cs
var call = UseCall(() => ThisLib.Get(iErrorMode));
var result = call.Packed(iLibrary, iFunction, iArguments);
oSuccess = result.Success;
oOutputs = result.Outputs;
oDetails = result.Details;

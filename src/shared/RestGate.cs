// Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

// Limit direct REST requests for CallLib to Security Managers and to users allowed by security code CALLREST.
// RequestUrl names the library that the REST caller asked for. A Function in another library that uses Call
// through a library reference therefore passes here for every user, as do BPMs and scheduled tasks.
// This does not cover the native ScheduledFunctionSvc, which runs any Function under its own address.
const string RestRefusal = "You are not allowed to use Call over REST. A Security Manager can allow you in security code CALLREST.";
Action RequireRestAccess = () =>
{
    var context = Epicor.Hosting.CallContext.Current;
    // Work that no web request started has no address, so it is not a REST caller.
    var url = context == null ? null : context.RequestUrl;
    if (url == null) return;
    // Route: .../efx/[staging/]{company}/{library}/{function}. Epicor matches it without regard to case.
    var parts = Uri.UnescapeDataString(url.AbsolutePath).Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length < 4 || !parts.Contains("efx", StringComparer.OrdinalIgnoreCase) ||
        !String.Equals(parts[parts.Length - 2], "CallLib", StringComparison.OrdinalIgnoreCase)) return;
    if (context.User == null) throw new Ice.BLException(RestRefusal);
    if (context.User.IsSecurityManager) return;
    // CheckSecurityAccess allows everyone when the code does not exist, so require the code first.
    if (Ice.TableCache.SecurityTableCache.GetByKey(Session.CompanyID, "CALLREST") != null &&
        Ice.Manager.Security.CheckSecurityAccess("CALLREST")) return;
    throw new Ice.BLException(RestRefusal);
};

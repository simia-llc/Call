# Security

Please report a vulnerability privately, by email to support@simia-llc.ai with "Call security" in the subject, not in a public issue. Say what you found, how to reproduce it, and which server version you run.

Do not post credentials, customer data, or exploitable security details in public issues.

Call runs the target as the signed-in user, in that user's company. It does not check whether that user should run the target, and neither does native InvokeFunction: it also runs private Functions and Functions in unpublished libraries. A caller who may use Call can therefore run any Function through it. A sensitive Function needs its own authorization check in its own code. Over REST, only Security Managers and users allowed by security code CALLREST may use Call. The SDK guide describes the setup and a known gap through the host's Function scheduler.

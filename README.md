# Call

Dynamic Function dispatch. Based on FunctionRunner.

Call invokes an Epicor Kinetic Function selected at runtime. Server callers pass actual objects. REST callers supply positional or named JSON arguments.

Call is the product. CallLib is its Function library. CallUBAQ is the required dispatch BAQ.

Version 1.1.0. Methods contract 1.

## Who can use Call over REST

Over REST, only Security Managers and users allowed by security code CALLREST can use Call. Server code that uses Call through a library reference works for every user.

A new CALLREST code allows everyone until you restrict it. Before you create the code, read [Who can use Call over REST](docs/SDK.md#who-can-use-call-over-rest). If you are updating from 1.0.0, read [Update from 1.0.0](docs/INSTALL.md#update-from-100).

This does not protect the Functions that Call runs. The Kinetic scheduler can run Functions without Call, so a sensitive Function needs its own authorization check.

## Start here

1. Read [Install Call](docs/INSTALL.md).
2. Select the matching package lane.
3. Install both packages as they are through Simia Setup (recommended), or import them by hand as the installation guide describes.
4. Review security settings for the intended callers. After a hand import, also set the real company and owner.
5. Read the [SDK guide](docs/SDK.md) for API contracts and examples.
6. Use [UseCall.cs](examples/UseCall.cs) for reusable server methods.

## Learn and extend Call

- [User guide](docs/LEARN-CALL.md)
- [How Call works](docs/HOW-IT-WORKS.md)
- [Transport contract](docs/TRANSPORT.md)

## Contents

- [SDK guide](docs/SDK.md).
- [AI integration guide](docs/AI.md) and [AI kit instructions](docs/AI-RELEASE.md).
- Portable AI archives in ai/ and an unpacked skill in skills/call/.
- Matching native package pairs in dist/4.3.200/, dist/5.1.100/, and dist/5.2.100/.
- [Build instructions](BUILD.md), [license status](LICENSE), and [notices](NOTICE.md).
- SHA-256 hashes in manifest.json for every distributed file except that manifest itself.

This bundle includes product source and package build steps.

The packages use sample company CALLDEMO and owner CALLOWNER. Simia Setup installs them as they are and sets the real company and owner. After a hand import, configure company mappings and ownership yourself. Either way, review security settings. Read the installation guide before use.

Epicor is a trademark or registered trademark of Epicor Software Corporation registered in the United States and other countries. Kinetic is a brand of Epicor Software Corporation. Simia is independent and not affiliated with Epicor.

## License

Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

See [LICENSE](LICENSE) and [NOTICE.md](NOTICE.md).

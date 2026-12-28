# Call native package lanes

A lane is one package pair built for one native Epicor Kinetic software package version. Use the lane that matches the destination's package version.

| Package version | Kinetic release | Required pair |
|---|---|---|
| 4.3.200 | 2024.2 | 4.3.200/CallLib.efxj and 4.3.200/CallUBAQ.baq |
| 5.1.100 | 2025.2 | 5.1.100/CallLib.efxj and 5.1.100/CallUBAQ.baq |
| 5.2.100 | 2026.100 | 5.2.100/CallLib.efxj and 5.2.100/CallUBAQ.baq |

Keep each pair together with its manifest and legal files. Never change a version header to claim compatibility.

All pairs use sample company CALLDEMO and owner CALLOWNER. Install them as they are through Simia Setup (recommended), or import them by hand and follow [installation](../docs/INSTALL.md) for company, ownership, security, and compilation settings.

Epicor is a trademark or registered trademark of Epicor Software Corporation registered in the United States and other countries. Kinetic is a brand of Epicor Software Corporation. Simia is independent and not affiliated with Epicor.

# Build Call

Use Python 3.10 or later. Build each lane listed in src/package/lanes.json, then the AI archives:

```text
python tools/build.py --lane <lane>
python tools/package_skill.py
```

This rebuilds the matching EFXJ/BAQ pair under dist for each lane, and both AI ZIPs under ai.
Every package input is in this checkout. The build uses only the Python standard library.
The default company CALLDEMO and owner CALLOWNER are public placeholders.
For a receiving installation, supply both inputs:

```text
python tools/build.py --lane 5.2.100 --company YOUR_COMPANY --owner YOUR_USER
```

Select the native package version supported by your installation. A build does not prove host compilation, permissions, or runtime behavior.

# Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.

"""Build native Call packages from maintained source. No server connection is used."""

import argparse
import hashlib
import html
import json
import re
import zipfile
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "src"
COPYRIGHT = "Copyright 2026 Simia LLC"
# Product release shown in the Epicor library description and the package manifest.
RELEASE = "1.1.0"
SOURCE_NOTICE = "// Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.\n\n"
# Names of the predecessor library and its helpers; none may reach a shipped body.
PREDECESSOR_NAMES = ("FunctionRunner", "BrowserLibraryInspector", "InvokeFunction")


def read_json(relative):
    return json.loads((SRC / relative).read_text(encoding="utf-8"))


def resolve_target(version=None, lane=None):
    """Select a package explicitly; environment names are not version identities."""
    if lane is not None:
        lanes = read_json("package/lanes.json")
        if lane not in lanes:
            raise ValueError(
                "Unknown lane: " + lane + "; use --version for an unqualified target"
            )
        selected = lanes[lane]["packageVersion"]
        if version is not None and version != selected:
            raise ValueError("Lane and package version disagree")
        return selected
    if version is None:
        raise ValueError(
            "Select --lane or --version explicitly; no environment-safe default exists"
        )
    if not re.fullmatch(r"\d+\.\d+\.\d+", version):
        raise ValueError("Version must have three numeric parts, such as 5.1.100")
    return version


def package_dir(version=None):
    return ROOT / "dist" / resolve_target(version)


def body(name):
    """Compose native bodies while retaining one legal header per Function."""
    code = (SRC / "functions" / (name + ".cs")).read_text(encoding="utf-8")

    def include(match):
        source = (SRC / match.group(1)).resolve()
        if not source.is_relative_to(SRC.resolve()):
            raise ValueError("Include outside source directory")
        return source.read_text(encoding="utf-8").removeprefix(SOURCE_NOTICE)

    code = re.sub(r"^// include: ([\w/.-]+)$", include, code, flags=re.M)
    if "__SIGNATURE_QUERY__" in code:
        query = json.dumps(read_json("queries/Signature.json"), separators=(",", ":"))
        code = code.replace("__SIGNATURE_QUERY__", query.replace('"', '""'))
    return code


def param(name, kind, output, order):
    value = dict(
        Response=output,
        ParameterID=order,
        ArgumentName=name,
        Order=order,
        DataType=kind,
        Optional=False,
        Description="",
    )
    # Native TypeRef.ClrObject and CreateArrayType metadata; CLR text alone is insufficient.
    obj = {"wellknownType": 0, "namespace": "System", "name": "Object", "options": 2}
    if kind == "System.Object":
        value["DataTypeInfo"] = json.dumps(obj, separators=(",", ":"))
    elif kind == "System.Object[]":
        value["DataTypeInfo"] = json.dumps(
            {
                "wellknownType": 5,
                "namespace": "System",
                "name": "Object[]",
                "options": 0,
                "elementType": obj,
            },
            separators=(",", ":"),
        )
    return value


def definitions():
    string = "System.String"
    array = "System.Object[]"
    dataset = "System.Data.DataSet"
    server_inputs = [
        ("iLibrary", string),
        ("iFunction", string),
        ("iArguments", array),
        ("iErrorMode", string),
    ]
    server_outputs = [
        ("oSuccess", "System.Boolean"),
        ("oOutputs", array),
        ("oDetails", dataset),
    ]
    rest_inputs = [
        (n, string) for n in ("iLibrary", "iFunction", "iArguments", "iErrorMode")
    ]
    rest_outputs = [
        ("oSuccess", "System.Boolean"),
        ("oOutputs", dataset),
        ("oDetails", dataset),
    ]
    specs = [
        (
            "Get",
            [("iErrorMode", string)],
            [("oMethods", dataset)],
            False,
            "Get reusable calling methods for this request.",
        ),
        (
            "Call",
            server_inputs,
            server_outputs,
            False,
            "Call a Function with an ordered array of real objects.",
        ),
        (
            "Packed",
            [
                (n, "System.Object" if n == "iArguments" else t)
                for n, t in server_inputs
            ],
            server_outputs,
            False,
            "Call a Function using a scalar, tuple or argument array.",
        ),
        (
            "Rest",
            rest_inputs,
            rest_outputs,
            False,
            "Call a Function using a JSON argument array.",
        ),
        (
            "RestNamed",
            rest_inputs,
            rest_outputs,
            False,
            "Call a Function using named JSON arguments.",
        ),
        (
            "RestCore",
            rest_inputs[:-1] + [("iNamed", "System.Boolean")] + rest_inputs[-1:],
            rest_outputs,
            True,
            "Shared JSON binding and result projection.",
        ),
        (
            "ReadSignature",
            [("iLibrary", string), ("iFunction", string)],
            [("oSignature", dataset)],
            True,
            "Read one Function signature and status with an unsaved query.",
        ),
    ]
    return specs


def build(out=None, version=None, company=None, owner=None):
    config = read_json("package/settings.json")
    if (company is None) != (owner is None):
        raise ValueError("Supply both --company and --owner for an installation build")
    if company is not None:
        if not company.strip() or not owner.strip():
            raise ValueError("Company and owner must not be blank")
        config.update(company=company, owner=owner)
    config["version"] = resolve_target(version)
    out = Path(out or package_dir(config["version"]))
    out.mkdir(parents=True, exist_ok=True)
    license_text = (ROOT / "LICENSE").read_text(encoding="utf-8")
    for name in ("LICENSE", "NOTICE.md"):
        (out / name).write_bytes((ROOT / name).read_bytes())
    functions = []
    for name, inputs, outputs, private, description in definitions():
        functions.append(
            dict(
                FunctionID=name,
                Description=description,
                Kind=2,
                RequireTransaction=False,
                SingleRowMode=False,
                Private=private,
                Disabled=False,
                Invalid=False,
                Thumbnail=None,
                Notes=description,
                FunctionSignature=[
                    param(n, t, response, i)
                    for response, parameters in [(False, inputs), (True, outputs)]
                    for i, (n, t) in enumerate(parameters, 1)
                ],
                Body=json.dumps(
                    {
                        "Code": body(name),
                        "Usings": "using System;\nusing System.Data;\nusing System.Collections.Generic;\nusing System.Linq;",
                    },
                    ensure_ascii=False,
                ),
            )
        )
    library = dict(
        OriginalID=config["libraryId"],
        Description="Call " + RELEASE + ": Dynamic Function dispatch.",
        GlobalID=config["libraryGlobalId"],
        EpicorVersion=config["version"],
        Revision=1,
        # Ship published so a hand import gives a working library; installers also set it explicitly.
        Published=True,
        Private=False,
        Disabled=False,
        Mode=0,
        AllowCustomCodeWidgets=False,
        AllowCustomCodeFunctions=True,
        DirectDBAccess=0,
        OwnedByCompany=config["company"],
        Owner=config["owner"],
        SharedWithGroup="",
        Notes="Dynamic Function dispatch. Based on FunctionRunner.\n\n"
        + license_text,
        Functions=functions,
        LibraryReferences=[
            {"ReferenceType": 0, "ReferenceID": "Newtonsoft.Json.dll"},
            {"ReferenceType": 0, "ReferenceID": "System.Text.Json.dll"},
            {"ReferenceType": 2, "ReferenceID": "ICE:BO:DynamicQuery"},
        ],
        LibraryMappings=[{"Company": config["company"], "Allowed": True}],
    )
    package = dict(
        Mode="Backup",
        Version=config["version"],
        SystemCode="ERP",
        LibraryId=config["libraryId"],
        Library=library,
    )
    (out / "CallLib.efxj").write_text(
        json.dumps(package, ensure_ascii=False, separators=(",", ":")),
        encoding="utf-8-sig",
    )
    names = (
        "BAQVersion",
        "DynamicQuery",
        "DynamicQueryDesign",
        "version",
        "BpMethodDataset",
        "QueryDependencies",
    )
    with zipfile.ZipFile(out / "CallUBAQ.baq", "w", zipfile.ZIP_DEFLATED) as archive:
        for name in names:
            raw = (SRC / "package" / name).read_bytes()
            if name in ("BAQVersion", "version"):
                raw = (
                    config["version"] + ".0" + ("\n" if name == "version" else "")
                ).encode()
            elif name in ("DynamicQuery", "DynamicQueryDesign", "BpMethodDataset"):
                tree = ET.fromstring(raw)
                ET.register_namespace("", tree.tag.split("}")[0][1:])
                # ElementTree drops namespace declarations used only inside XPath strings.
                # DataSet key/relationship selectors use mstns; keep that schema binding.
                for schema in tree.findall("{http://www.w3.org/2001/XMLSchema}schema"):
                    schema.set("xmlns:mstns", schema.attrib["targetNamespace"])
                for row in tree:
                    if row.tag.startswith("{http://www.w3.org/2001/XMLSchema}"):
                        continue
                    for field in list(row):
                        key = field.tag.split("}")[-1]
                        # Audit values belong to the importing system, not the package.
                        if key == "LastUpdated":
                            row.remove(field)
                        elif key == "SysRevID":
                            field.text = "0"
                        elif key == "SysRowID":
                            field.text = "00000000-0000-0000-0000-000000000000"
                        elif key in ("AuthorID", "LastUpdatedBy"):
                            field.text = None
                        elif key == "Company":
                            field.text = config["company"]
                        elif key == "Owner":
                            field.text = config["owner"]
                        elif key == "TypeInfo" and field.text:
                            # UBAQ result schemas carry company/query identities inside JSON.
                            info = json.loads(field.text)
                            if "company" in info:
                                info["company"] = config["company"]
                            if "query" in info:
                                info["query"] = config["queryId"]
                            field.text = json.dumps(info, separators=(",", ":"))
                        elif key == "Version":
                            field.text = config["version"] + ".0"
                        elif (
                            key == "Description"
                            and row.tag.split("}")[-1] == "DynamicQueryDesigner"
                        ):
                            # Keep the full license with a BAQ exported without its sibling files.
                            field.text = (
                                "CallUBAQ dispatch for Call.\n\n" + license_text
                            )
                        elif key == "BpMethodCode":
                            field.text = re.sub(
                                r"^Ice\.[^/]+/",
                                "Ice." + config["company"] + "/",
                                field.text,
                            )
                        elif key == "BusinessObject" and name == "BpMethodDataset":
                            field.text = config["company"] + "/" + config["queryId"]
                        elif key == "Body":
                            # Preserve the native XAML namespaces/prefixes while replacing only Code.
                            field.text = field.text.replace(
                                'AdditionalUsings="{x:Null}"',
                                'AdditionalUsings="using System;&#10;using System.Data;&#10;using System.Linq;"',
                            )
                            field.text = field.text.replace(
                                "__CALL_CODE__",
                                html.escape(
                                    (SRC / "bpm/Call.cs").read_text(encoding="utf-8"), quote=True
                                ).replace("\n", "&#10;"),
                            )
                raw = ET.tostring(tree, encoding="utf-8")
            entry = zipfile.ZipInfo(name, (2026, 1, 1, 0, 0, 0))
            entry.compress_type = zipfile.ZIP_DEFLATED
            archive.writestr(entry, raw)
    validate(out)
    lanes = read_json("package/lanes.json")
    manifest = {
        "product": "Call",
        "version": RELEASE,
        "contract": 1,
        "copyright": COPYRIGHT,
        "license": "Apache-2.0",
        "licenseStatus": "Copyright 2026 Simia LLC. Licensed under the Apache License, Version 2.0.",
        "installationTemplate": config["company"] == "YOUR_COMPANY"
        or config["owner"] == "YOUR_USER",
        "installationDefaults": {
            "company": config["company"],
            "owner": config["owner"],
        },
        "licenseFiles": {
            name: hashlib.sha256((out / name).read_bytes()).hexdigest()
            for name in ("LICENSE", "NOTICE.md")
        },
        "targetEpicorPackageVersion": config["version"],
        "lane": config["version"] if config["version"] in lanes else None,
        "compatibilityProfile": lanes.get(config["version"]),
        "releaseQualified": False,
        "nativeQualification": "Not performed by the local build",
        "files": {
            p.name: hashlib.sha256(p.read_bytes()).hexdigest()
            for p in [out / "CallLib.efxj", out / "CallUBAQ.baq"]
        },
        "source": {
            str(p.relative_to(ROOT))
            .replace("\\", "/"): hashlib.sha256(p.read_bytes())
            .hexdigest()
            for p in sorted(SRC.rglob("*"))
            if p.is_file()
        },
    }
    (out / "manifest.json").write_text(
        json.dumps(manifest, indent=2) + "\n", encoding="utf-8"
    )
    return manifest


def require(condition, message):
    # Validation must also run under python -O, which strips assert statements.
    if not condition:
        raise ValueError("Package check failed: " + message)


def validate(out):
    package = json.loads((out / "CallLib.efxj").read_text(encoding="utf-8-sig"))
    require(package["LibraryId"] == "CallLib", "library ID")
    require(len(package["Library"]["Functions"]) == 7, "seven Functions")
    for f in package["Library"]["Functions"]:
        name = f["FunctionID"]
        require(json.loads(f["Body"])["Code"] == body(name), name + " body matches source")
        for direction in (False, True):
            args = [p for p in f["FunctionSignature"] if p["Response"] == direction]
            require(len({p["ArgumentName"] for p in args}) == len(args), name + " unique parameter names")
            prefix = "o" if direction else "i"
            require(
                all(re.fullmatch(prefix + "[A-Za-z0-9]+", p["ArgumentName"]) for p in args),
                name + " parameter names start with " + prefix,
            )
        require(not any(x in f["Body"] for x in PREDECESSOR_NAMES), name + " has no predecessor names")
    with zipfile.ZipFile(out / "CallUBAQ.baq") as archive:
        require(archive.testzip() is None, "CallUBAQ archive integrity")
        root = ET.fromstring(archive.read("BpMethodDataset"))
        directives = [r for r in root if r.tag.split("}")[-1] == "BpDirective"]
        require(len(directives) == 1, "one CallUBAQ directive")
        row = {n.tag.split("}")[-1]: n.text for n in directives[0]}
        require(row["Name"] == "CallUBAQ" and "/CallUBAQ.GetList" in row["BpMethodCode"],
                "directive bound to CallUBAQ.GetList")
        workflow = ET.fromstring(row["Body"])
        codes = [n.attrib["Code"] for n in workflow.iter() if "Code" in n.attrib]
        require(codes == [(SRC / "bpm/Call.cs").read_text(encoding="utf-8")], "directive code matches source")
        # The dispatch directive calls the BPM host's InvokeFunction method, so only the library name is refused here.
        for member in archive.namelist():
            require(b"FunctionRunner" not in archive.read(member), member + " has no predecessor library name")
    return True


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--out", type=Path)
    parser.add_argument(
        "--version", help="Package version verified from the destination environment"
    )
    parser.add_argument("--lane", help="Version lane from src/package/lanes.json")
    parser.add_argument("--company", help="Destination company ID")
    parser.add_argument("--owner", help="Destination user ID")
    args = parser.parse_args()
    try:
        version = resolve_target(args.version, args.lane)
    except ValueError as error:
        parser.error(str(error))
    print(
        json.dumps(
            build(args.out, version, args.company, args.owner)["files"], indent=2
        )
    )

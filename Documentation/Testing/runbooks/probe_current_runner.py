#!/usr/bin/env python3
"""Offline runbook prerequisites only; NEVER connects to SQL or builds with a foreign ABI.

Exit 2 = BLOCKED. Exit 0 = tools/config appear present, not a successful SQL/native
acceptance claim. Records tool paths/versions, never connection/password env values.
"""
import argparse
import json
import os
from pathlib import Path
import platform
import shutil
import subprocess
import sys


def version(command):
    try:
        p = subprocess.run(command, capture_output=True, text=True, timeout=20)
        text = (p.stdout + p.stderr).strip()
        return {"exit_code": p.returncode, "first_line": text.splitlines()[0] if text else ""}
    except (OSError, subprocess.TimeoutExpired) as error:
        return {"status": "UNAVAILABLE", "type": type(error).__name__}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[3]
    tools = {name: shutil.which(name) for name in ("cmake", "ninja", "cl", "msbuild", "MSBuild.exe", "dumpbin", "sqlcmd", "pwsh", "wine", "docker", "dotnet")}
    custom_dotnet = Path.home() / ".dotnet/dotnet"
    dotnet = tools["dotnet"] or (str(custom_dotnet) if custom_dotnet.is_file() else None)
    windows = platform.system() == "Windows"
    vs80_root = os.environ.get("VSINSTALLDIR", r"C:\Program Files (x86)\Microsoft Visual Studio 8")
    vc80 = Path(vs80_root) / "VC/bin/cl.exe"
    native_reasons = []
    if not windows:
        native_reasons.append("runner-is-not-Windows; no approved Wine+VC80 route configured")
    if not tools["cl"]:
        native_reasons.append("MSVC-cl-not-on-PATH")
    if not (tools["msbuild"] or tools["MSBuild.exe"]):
        native_reasons.append("MSBuild-not-on-PATH")
    if not windows or not vc80.is_file():
        native_reasons.append("verified-VC80-toolchain-unavailable")
    if not tools["ninja"]:
        native_reasons.append("Ninja-not-on-PATH")
    if not tools["dumpbin"]:
        native_reasons.append("PE-x86-inspector-unavailable")
    sql_reasons = []
    if not tools["sqlcmd"]:
        sql_reasons.append("classic-ODBC-sqlcmd-not-installed")
    if not os.environ.get("KITOFILTER_TOOL_FILTER_DB"):
        sql_reasons.append("authorized-isolated-Filter-DB-connection-not-configured")
    if not dotnet:
        sql_reasons.append("dotnet10-not-found")
    result = {"probe": "OFFLINE_PREREQUISITES_ONLY", "source_head": version(["git", "-C", str(root), "rev-parse", "HEAD"]),
              "os": platform.system(), "release": platform.release(), "tools": tools,
              "dotnet": version([dotnet, "--version"]) if dotnet else None,
              "cmake": version([tools["cmake"], "--version"]) if tools["cmake"] else None,
              "B-1": {"status": "BLOCKED" if native_reasons else "NEEDS_MANUAL_TOOLSET_SDK_AND_BUILD_VERIFICATION", "reasons": native_reasons},
              "B-2": {"status": "BLOCKED" if sql_reasons else "NEEDS_AUTHORIZED_LIVE_SQL_REHEARSAL", "reasons": sql_reasons},
              "live_sql_commands": "NOT EXECUTED", "windows_native_builds": "NOT EXECUTED",
              "secrets": "Connection/password environment values are never recorded."}
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as output:
        json.dump(result, output, indent=2); output.write("\n")
    print(json.dumps(result, indent=2))
    return 2 if native_reasons or sql_reasons else 0


if __name__ == "__main__":
    raise SystemExit(main())

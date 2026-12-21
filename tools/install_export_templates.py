#!/usr/bin/env python3
"""Install the Godot 4.8 .NET export templates that tools/build.py needs.

Downloads the official .tpz (about 1 GB, cached), checks its SHA512, and extracts only the
Windows and Linux x86_64 release/debug templates into Godot's export template folder.
Python standard library only. Works on Windows, Linux and macOS.

When upgrading Godot, update the constants below together with GODOT_VERSION in
.github/actions/setup-godot/action.yml.
"""

import argparse
import hashlib
import os
import shutil
import sys
import urllib.request
import zipfile
from pathlib import Path

GODOT_VERSION = "4.8-stable"
# Godot names the export template folder after `godot --version` up to and including "mono".
TEMPLATES_DIR_NAME = "4.8.stable.mono"
TPZ = "Godot_v4.8-stable_mono_export_templates.tpz"
URL = f"https://github.com/godotengine/godot-builds/releases/download/{GODOT_VERSION}/{TPZ}"
# From https://github.com/godotengine/godot-builds/releases/download/4.8-stable/SHA512-SUMS.txt
TPZ_SHA512 = "50110c0834c8a5bd183aba85842d6836798084f22f25874d8289f2a4605e2192b732aba35d9298deb46314765f36f8461526fa655f0660fc58495535b130992c"

# Members of the .tpz (under "templates/") that are extracted; everything else is skipped.
WANTED = [
    "version.txt",
    "windows_release_x86_64.exe",
    "windows_debug_x86_64.exe",
    "windows_release_x86_64_console.exe",
    "windows_debug_x86_64_console.exe",
    "linux_release.x86_64",
    "linux_debug.x86_64",
]


def default_download_dir() -> Path:
    return Path.home() / ".cache" / "knight-platformer" / "godot"


def default_templates_dir() -> Path:
    if sys.platform == "win32":
        base = Path(os.environ.get("APPDATA") or Path.home() / "AppData" / "Roaming")
        return base / "Godot" / "export_templates" / TEMPLATES_DIR_NAME
    if sys.platform == "darwin":
        return Path.home() / "Library" / "Application Support" / "Godot" / "export_templates" / TEMPLATES_DIR_NAME
    base = Path(os.environ.get("XDG_DATA_HOME") or Path.home() / ".local" / "share")
    return base / "godot" / "export_templates" / TEMPLATES_DIR_NAME


def sha512_of(path: Path) -> str:
    digest = hashlib.sha512()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def download(target: Path) -> None:
    print(f"Downloading {URL}")
    partial = target.with_name(target.name + ".part")
    with urllib.request.urlopen(URL) as response, partial.open("wb") as out:  # noqa: S310 (fixed https URL)
        total = int(response.headers.get("Content-Length") or 0)
        done = 0
        while True:
            chunk = response.read(1024 * 1024)
            if not chunk:
                break
            out.write(chunk)
            done += len(chunk)
            if total:
                print(f"\r  {done // (1024 * 1024)} / {total // (1024 * 1024)} MiB", end="", flush=True)
    print()
    partial.replace(target)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--download-dir", type=Path, default=default_download_dir(), help="where the .tpz is cached")
    parser.add_argument("--templates-dir", type=Path, default=default_templates_dir(), help="where to install the templates")
    parser.add_argument("--tpz", type=Path, help="use this local .tpz instead of downloading")
    parser.add_argument("--sha512", default=TPZ_SHA512, help="expected checksum (test-only override; the pinned one is the default)")
    args = parser.parse_args()

    tpz = args.tpz
    cached = tpz is None
    if tpz is None:
        args.download_dir.mkdir(parents=True, exist_ok=True)
        tpz = args.download_dir / TPZ
        if tpz.exists():
            print(f"Using cached {tpz}")
        else:
            download(tpz)
    elif not tpz.exists():
        print(f"error: {tpz} does not exist", file=sys.stderr)
        return 1

    # The checksum is checked on every run, cached or not.
    actual = sha512_of(tpz)
    if actual != args.sha512.lower():
        print(f"error: SHA512 mismatch for {tpz}\n  expected {args.sha512}\n  actual   {actual}", file=sys.stderr)
        if cached:
            tpz.unlink()
            print("Deleted the cached download (it may be partial or corrupt). Run the script again.", file=sys.stderr)
        return 1
    print("SHA512 ok")

    with zipfile.ZipFile(tpz) as archive:
        names = set(archive.namelist())
        missing = [name for name in WANTED if f"templates/{name}" not in names]
        if missing:
            print(f"error: {tpz.name} does not contain: {', '.join(missing)}", file=sys.stderr)
            return 1
        args.templates_dir.mkdir(parents=True, exist_ok=True)
        for name in WANTED:
            destination = args.templates_dir / name
            with archive.open(f"templates/{name}") as source, destination.open("wb") as out:
                shutil.copyfileobj(source, out)
            if not name.endswith(".exe") and name != "version.txt":
                destination.chmod(0o755)
        print(f"Installed {len(WANTED)} files into {args.templates_dir}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

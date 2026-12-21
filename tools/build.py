#!/usr/bin/env python3
"""Build the C# solution and export the game for Windows and Linux into build/ (gitignored).

    python3 tools/build.py            # Linux, WSL, macOS
    py tools\\build.py                 # Windows

Needs the Godot 4.8 .NET editor (on PATH, in $GODOT, or --godot) and the matching export
templates (python3 tools/install_export_templates.py, or the editor's Manage Export Templates).
Python standard library only.

Exit codes: 0 ok, 1 build/export/smoke failure, 2 prerequisite missing or a usage error
(argparse also exits 2 for bad arguments).
"""

import argparse
import os
import re
import shutil
import subprocess
import sys
import tarfile
import zipfile
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
GAME = REPO / "game"
BUILD = REPO / "build"

REQUIRED_VERSION_PREFIX = "4.8.stable.mono"

PRESETS = {
    "windows": {
        "name": "Windows",
        "output": BUILD / "windows" / "knight-platformer.exe",
        "templates": ["windows_{kind}_x86_64.exe"],
    },
    "linux": {
        "name": "Linux",
        "output": BUILD / "linux" / "knight-platformer.x86_64",
        "templates": ["linux_{kind}.x86_64"],
    },
}

# The same patterns CI uses to find errors in Godot's output (see .github/workflows/ci.yml).
ERROR_LINE = re.compile(r"^(ERROR|SCRIPT ERROR|USER ERROR)|Unhandled exception|handle_crash|Process terminated")


def fail(message: str, code: int = 1) -> "None":
    print(f"error: {message}", file=sys.stderr)
    sys.exit(code)


def find_godot(explicit: str | None) -> str:
    candidate = explicit or os.environ.get("GODOT") or shutil.which("godot")
    if not candidate:
        fail("Godot not found. Put `godot` on PATH, set $GODOT, or pass --godot PATH.", 2)
    return candidate


def godot_version(godot: str) -> str:
    try:
        result = subprocess.run([godot, "--version"], capture_output=True, text=True, check=True)
    except (OSError, subprocess.CalledProcessError) as error:
        fail(f"could not run `{godot} --version`: {error}", 2)
    version = result.stdout.strip()
    if not version.startswith(REQUIRED_VERSION_PREFIX):
        fail(f"Godot {version!r} is not the pinned {REQUIRED_VERSION_PREFIX} (.NET) build.", 2)
    return version


def templates_dir(version: str) -> Path:
    name = version[: version.index("mono") + len("mono")]
    if sys.platform == "win32":
        base = Path(os.environ.get("APPDATA") or Path.home() / "AppData" / "Roaming")
        return base / "Godot" / "export_templates" / name
    if sys.platform == "darwin":
        return Path.home() / "Library" / "Application Support" / "Godot" / "export_templates" / name
    base = Path(os.environ.get("XDG_DATA_HOME") or Path.home() / ".local" / "share")
    return base / "godot" / "export_templates" / name


def check_templates(version: str, presets: list[str], debug: bool) -> None:
    directory = templates_dir(version)
    kind = "debug" if debug else "release"
    missing = [
        directory / pattern.format(kind=kind)
        for key in presets
        for pattern in PRESETS[key]["templates"]
        if not (directory / pattern.format(kind=kind)).exists()
    ]
    if missing:
        print("Export templates are missing:", file=sys.stderr)
        for path in missing:
            print(f"  {path}", file=sys.stderr)
        print(
            "Install them with `python3 tools/install_export_templates.py` (about 1 GB download), "
            "or in the editor: Editor > Manage Export Templates.",
            file=sys.stderr,
        )
        sys.exit(2)


def run_logged(command: list[str], log: Path, cwd: Path) -> tuple[int, bool]:
    """Runs a command, streams its output, saves it to `log`. Returns (exit code, error lines seen)."""
    log.parent.mkdir(parents=True, exist_ok=True)
    errors = False
    env = dict(os.environ)
    if os.environ.get("CI") == "true":
        # The export's `dotnet publish` restores too: on CI it must match the committed lock files.
        env["RestoreLockedMode"] = "true"
    with log.open("w", encoding="utf-8") as stream:
        try:
            process = subprocess.Popen(
                command, cwd=cwd, env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace"
            )
        except OSError as error:
            fail(f"could not run `{command[0]}`: {error}. Is it installed and executable?", 2)
        assert process.stdout is not None
        for line in process.stdout:
            print(line, end="")
            stream.write(line)
            if ERROR_LINE.search(line):
                errors = True
        return process.wait(), errors


def clean_outputs(presets: list[str]) -> None:
    for key in presets:
        directory = PRESETS[key]["output"].parent
        if BUILD.resolve() not in directory.resolve().parents:
            fail(f"refusing to delete {directory}: not inside {BUILD}")
        shutil.rmtree(directory, ignore_errors=True)
        directory.mkdir(parents=True)


def anonymous(info: tarfile.TarInfo) -> tarfile.TarInfo:
    """Tar filter: don't record who built the archive."""
    info.uid = info.gid = 0
    info.uname = info.gname = ""
    return info


def archive(key: str) -> Path:
    source = PRESETS[key]["output"].parent
    if key == "windows":
        target = BUILD / "knight-platformer-windows.zip"
        with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as zipped:
            for path in sorted(source.rglob("*")):
                if path.is_file():
                    zipped.write(path, Path("knight-platformer") / path.relative_to(source))
    else:
        target = BUILD / "knight-platformer-linux.tar.gz"
        with tarfile.open(target, "w:gz") as tarred:
            # tarfile keeps the file mode, so the executable bit survives.
            tarred.add(source, arcname="knight-platformer", filter=anonymous)
    return target


def smoke(output: Path, log: Path) -> None:
    if sys.platform == "win32" or not output.exists():
        fail(f"smoke test needs the Linux export on a Linux host ({output})")
    print(f"\nSmoke test: {output.name} --headless --quit-after 60")
    code, errors = run_logged([str(output), "--headless", "--quit-after", "60"], log, output.parent)
    text = log.read_text(encoding="utf-8")
    if code != 0 or errors or "main scene ready" not in text:
        fail(f"smoke test failed (exit {code}, error lines: {errors}, started: {'main scene ready' in text}); see {log}")
    print("Smoke test passed.")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--godot", help="path to the Godot 4.8 .NET editor (default: $GODOT, then PATH)")
    parser.add_argument("--preset", choices=["windows", "linux", "all"], default="all")
    parser.add_argument("--debug", action="store_true", help="export debug builds instead of release")
    parser.add_argument("--skip-build", action="store_true", help="skip `dotnet build` (the export publishes anyway)")
    parser.add_argument("--archive", action="store_true", help="also write build/*.zip and build/*.tar.gz")
    parser.add_argument("--smoke", action="store_true", help="run the Linux export headless for 60 frames")
    parser.add_argument("--check", action="store_true", help="only check prerequisites")
    args = parser.parse_args()

    presets = list(PRESETS) if args.preset == "all" else [args.preset]
    if args.smoke and "linux" not in presets:
        parser.error("--smoke needs the linux preset")

    godot = find_godot(args.godot)
    version = godot_version(godot)
    check_templates(version, presets, args.debug)
    print(f"Godot {version}, templates found in {templates_dir(version)}")
    if args.check:
        return 0

    if not args.skip_build:
        print("\n== dotnet build ==")
        try:
            build_code = subprocess.run(["dotnet", "build"], cwd=REPO).returncode
        except OSError as error:
            fail(f"could not run `dotnet build`: {error}. Is the .NET 10 SDK installed and on PATH?", 2)
        if build_code != 0:
            fail("dotnet build failed")

    print("\n== import ==")
    code, errors = run_logged([godot, "--headless", "--path", str(GAME), "--import"], BUILD / "logs" / "import.log", REPO)
    if code != 0 or errors:
        fail(f"import failed (exit {code}); see {BUILD / 'logs' / 'import.log'}")

    clean_outputs(presets)
    mode = "--export-debug" if args.debug else "--export-release"
    for key in presets:
        preset = PRESETS[key]
        output: Path = preset["output"]
        log = BUILD / "logs" / f"{key}.log"
        print(f"\n== export {preset['name']} ==")
        code, errors = run_logged([godot, "--headless", "--path", str(GAME), mode, preset["name"], str(output)], log, REPO)
        if code != 0 or errors or not output.exists():
            fail(f"export of {preset['name']} failed (exit {code}, error lines: {errors}, output exists: {output.exists()}); see {log}")

    if args.smoke:
        smoke(PRESETS["linux"]["output"], BUILD / "logs" / "smoke.log")

    print("\nOutputs:")
    for key in presets:
        print(f"  {PRESETS[key]['output']}")
    if args.archive:
        for key in presets:
            print(f"  {archive(key)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())

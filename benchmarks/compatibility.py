"""Check that default batch translation preserves tracked C# text. No C# compilation is performed."""

import argparse
import os
import subprocess
import tempfile
from codecs import BOM_UTF8
from pathlib import Path

REPO = Path(__file__).resolve().parents[1]


def tracked_sources():
    listing = subprocess.check_output(
        ["git", "ls-files", "-z", "--", "src", "tests", "samples"], cwd=REPO, timeout=60
    )
    paths = [Path(os.fsdecode(name)) for name in listing.split(b"\0") if name.endswith(b".cs")]
    if not paths:
        raise ValueError("No tracked C# sources found in src, tests or samples.")
    return paths


def with_marker(data):
    # Force the lexer even when the file contains no binding-like text.
    newline = b"\r\n" if b"\r\n" in data else b"\n"
    if data and not data.endswith((b"\n", b"\r")):
        data += newline
    return data + b"// :=" + newline


def verify(compiler, work, paths):
    inputs = work / "inputs"
    expected = {}
    for path in paths:
        source = inputs / path.with_suffix(".autocs")
        source.parent.mkdir(parents=True, exist_ok=True)
        data = with_marker((REPO / path).read_bytes())
        source.write_bytes(data)
        expected[path] = data.removeprefix(BOM_UTF8)
    manifest = work / "sources.list"
    manifest.write_bytes("".join(f"{path.with_suffix('.autocs')}\n" for path in paths).encode("utf-8"))

    for configuration in ("Debug", "Release"):
        symbols = f"TRACE,{configuration.upper()},NET,NET8_0,NET8_0_OR_GREATER,NETCOREAPP"
        output = work / configuration
        subprocess.run(["dotnet", compiler, "--batch", manifest, output, symbols],
                       cwd=inputs, check=True, timeout=60)
        for path, data in expected.items():
            relative = path.with_suffix(".autocs")
            generated = (output / (str(relative) + ".g.cs")).read_bytes().removeprefix(BOM_UTF8)
            directive = f'#line 1 "{inputs / relative}"\n'.encode("utf-8")
            if not generated.startswith(directive):
                raise ValueError(f"{configuration}: unexpected #line directive for {path}")
            if generated[len(directive):] != data:
                raise ValueError(f"{configuration}: translation changed {path}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--artifacts-path", required=True, type=Path)
    parser.add_argument("--compiler", type=Path)
    args = parser.parse_args()
    root = args.artifacts_path.resolve()
    if root.is_relative_to(REPO):
        parser.error("Choose an artifacts directory outside the checkout.")
    compiler = (args.compiler or root / "bin/Automate.NET.Compiler/release/Automate.NET.Compiler.dll").resolve()
    if not compiler.is_file():
        parser.error(f"Missing compiler: {compiler}")
    root.mkdir(parents=True, exist_ok=True)
    try:
        paths = tracked_sources()
        with tempfile.TemporaryDirectory(prefix="compatibility-", dir=root) as temp:
            verify(compiler, Path(temp), paths)
    except (OSError, ValueError, subprocess.SubprocessError) as error:
        parser.exit(1, f"{error}\n")
    print(f"Default batch translation preserved {len(paths)} tracked C# files with both Debug and Release symbols.")
    print("C# compilation was not performed.")


if __name__ == "__main__":
    main()

"""Build the offline Windows application with the installed desktop compiler."""

import os
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parent


def compile_cs(output, sources, *, window=False, resources=(), extra_refs=()):
    framework = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319"
    vswhere = (
        Path(os.environ["ProgramFiles(x86)"])
        / "Microsoft Visual Studio/Installer/vswhere.exe"
    )
    compilers = (
        subprocess.check_output(
            [
                vswhere,
                "-latest",
                "-products",
                "*",
                "-requires",
                "Microsoft.Component.MSBuild",
                "-find",
                r"MSBuild\**\Roslyn\csc.exe",
            ],
            text=True,
        ).splitlines()
        if vswhere.exists()
        else []
    )
    if not compilers:
        raise SystemExit(
            "Install Visual Studio Build Tools with the desktop C# compiler to build ImageFit."
        )
    output.parent.mkdir(parents=True, exist_ok=True)
    references = [
        "System.dll",
        "System.Core.dll",
        "System.Xml.dll",
        "System.Xaml.dll",
        "System.Windows.Forms.dll",
        "WPF/WindowsBase.dll",
        "WPF/PresentationCore.dll",
        "WPF/PresentationFramework.dll",
    ]
    subprocess.run(
        [
            compilers[0],
            "/nologo",
            "/noconfig",
            "/nostdlib+",
            "/utf8output",
            "/deterministic+",
            "/warnaserror+",
            "/optimize+",
            "/target:" + ("winexe" if window else "exe"),
            "/platform:x64",
            "/codepage:65001",
            "/out:" + str(output),
            *resources,
            "/r:" + str(framework / "mscorlib.dll"),
            *["/r:" + str(framework / ref) for ref in [*references, *extra_refs]],
            *sources,
        ],
        cwd=ROOT,
        check=True,
    )


def build():
    output = ROOT / "dist/ImageFit.exe"
    compile_cs(
        output,
        sorted(p.relative_to(ROOT) for p in (ROOT / "src").glob("*.cs")),
        window=True,
        resources=["/resource:src/Main.xaml,Main.xaml", "/win32icon:src/ImageFit.ico"],
    )
    print(
        "Built dist/ImageFit.exe ({} bytes)".format(output.stat().st_size), flush=True
    )


if __name__ == "__main__":
    build()

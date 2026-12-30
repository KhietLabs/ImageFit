"""Package only the tested portable executable and its user documentation."""

from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo
from io import BytesIO
from build import ROOT

ZIP = ROOT / "release/ImageFit-0.2.0-windows-x64.zip"


def payload(exe: Path):
    files = {"ImageFit.exe": exe.read_bytes()}
    for name in ("README.md", "PRIVACY.md", "NOTICES.md", "CHANGELOG.md"):
        files[name] = (ROOT / name).read_bytes()
    stream = BytesIO()
    with ZipFile(stream, "w") as z:
        for name, data in files.items():
            item = ZipInfo(name, (2026, 12, 13, 0, 0, 0))
            item.create_system = 0
            item.external_attr = 32
            z.writestr(item, data, compress_type=ZIP_DEFLATED, compresslevel=9)
    data = stream.getvalue()
    with ZipFile(BytesIO(data)) as z:
        if (
            z.namelist() != list(files)
            or z.testzip()
            or any(z.read(f) != expected for f, expected in files.items())
        ):
            raise ValueError("Package content mismatch")
    return data

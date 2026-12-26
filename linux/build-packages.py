"""Build the Debian package and the Arch source kit without host packaging tools."""
import hashlib
import io
from pathlib import Path
import tarfile

HERE = Path(__file__).resolve().parent
VERSION = "1.1.0"
NAME = "crossair-" + VERSION
OUT = HERE / "dist"

def text(name):
    return (HERE / name).read_text(encoding="utf-8-sig").encode()

def tar(files):
    stream = io.BytesIO()
    with tarfile.open(fileobj=stream, mode="w:gz") as archive:
        for name, (payload, mode) in files.items():
            entry = tarfile.TarInfo(name)
            entry.size, entry.mode = len(payload), mode
            archive.addfile(entry, io.BytesIO(payload))
    return stream.getvalue()

def ar(files):
    result = bytearray(b"!<arch>\n")
    for name, payload in files.items():
        result.extend(f"{name+'/':16}{0:<12}{0:<6}{0:<6}{'100644':<8}{len(payload):<10}`\n".encode())
        result.extend(payload)
        if len(payload) % 2:
            result.extend(b"\n")
    return result

def main():
    OUT.mkdir(exist_ok=True)
    windows = HERE.parent / "crossAir"
    if not windows.is_dir():
        windows = HERE.parent
    files = {
        "crossair": (text("crossair"), 0o755),
        "crossair.py": (text("crossair.py"), 0o644),
        "crossair.desktop": (text("crossair.desktop"), 0o644),
        "MintPulse.gif": ((windows / "MintPulse.gif").read_bytes(), 0o644),
        "crossAir.png": ((windows / "crossAir.png").read_bytes(), 0o644),
    }
    source = tar({f"{NAME}/{name}": item for name, item in files.items()})
    checksum = hashlib.sha256(source).hexdigest()
    recipe = text("PKGBUILD.in").replace(b"CHECKSUM", checksum.encode())
    (OUT / f"{NAME}-arch-kit.tar.gz").write_bytes(tar({
        "PKGBUILD": (recipe, 0o644),
        f"{NAME}.tar.gz": (source, 0o644),
    }))
    paths = {
        "crossair": "usr/bin/crossair",
        "crossair.py": "usr/share/crossair/crossair.py",
        "MintPulse.gif": "usr/share/crossair/MintPulse.gif",
        "crossair.desktop": "usr/share/applications/crossair.desktop",
        "crossAir.png": "usr/share/icons/hicolor/128x128/apps/crossair.png",
    }
    control = (
        f"Package: crossair\nVersion: {VERSION}-1\nArchitecture: all\n"
        "Maintainer: crossAir contributors\n"
        "Depends: python3, python3-pyqt5\nSection: utils\nPriority: optional\n"
        "Description: Customizable crosshair overlay for X11\n"
        " Includes a live editor, PNG and GIF support, and saved designs.\n"
    ).encode()
    (OUT / f"crossair_{VERSION}-1_all.deb").write_bytes(ar({
        "debian-binary": b"2.0\n",
        "control.tar.gz": tar({"control": (control, 0o644)}),
        "data.tar.gz": tar({paths[name]: item for name, item in files.items()}),
    }))

if __name__ == "__main__":
    main()


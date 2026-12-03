#!/usr/bin/env python3
"""Build an installable ZIP. Never bundle reference/test assemblies or build output."""
from pathlib import Path
import hashlib
import zipfile

ROOT = Path(__file__).resolve().parents[1]
MODULES = {
    "HostileEntropyDump.dll", "HostileEntropyDump.Collars.dll",
    "HostileEntropyDump.UltraBalance.dll", "HostileEntropyDump.Awakening.dll",
}
actual = {p.name for p in (ROOT / "Assemblies").glob("*.dll")}
if actual != MODULES:
    raise SystemExit(f"Unexpected/missing DLLs: {actual ^ MODULES}")
files = [ROOT / "README.md"]
for name in ("About", "Assemblies", "Defs", "Patches", "Textures"):
    files.extend(p for p in (ROOT / name).rglob("*") if p.is_file() and p.suffix.lower() in {".xml", ".png", ".dll"})
# Preserve the existing archive convention: include inspectable source,
# but never bin/obj, fixtures, downloaded packages or reference DLLs.
files.extend(p for p in (ROOT / "Source").rglob("*") if p.is_file()
             and p.suffix.lower() in {".cs", ".csproj"}
             and not {"bin", "obj"}.intersection(p.relative_to(ROOT / "Source").parts))
archive = ROOT / "HostileEntropyDump.zip"
with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as out:
    for p in sorted(files):
        name = "HostileEntropyDump/" + p.relative_to(ROOT).as_posix()
        info = zipfile.ZipInfo(name, date_time=(2026, 11, 28, 0, 0, 0))
        info.compress_type = zipfile.ZIP_DEFLATED
        info.external_attr = 0o100644 << 16
        out.writestr(info, p.read_bytes())
with zipfile.ZipFile(archive) as check:
    assert check.testzip() is None
    assert len(check.namelist()) == len(files)
    for p in files:
        assert check.read("HostileEntropyDump/" + p.relative_to(ROOT).as_posix()) == p.read_bytes()
print(f"{archive.name}: {len(files)} files, {archive.stat().st_size} bytes")
print("SHA256:", hashlib.sha256(archive.read_bytes()).hexdigest())

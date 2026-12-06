"""python -I tools/package_release.py
Builds the Thunderstore package release/ShipPainter-<version>.zip: manifest.json, icon.png, README.md (the player
README in release/), CHANGELOG.md, LICENSE, CREDITS.md and plugins/ShipPainter/ShipPainter.dll. Build the DLL first
(dotnet build -c Release in src/ShipPainter)."""
import json, os, re, subprocess, sys, zipfile

R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

# Thunderstore's rule: no test code in a release. This mod has none; the check is here so none can slip in later.
# Searched for in the whole decompiled DLL.
TEST_CODE = [r"\bSelfTest", r"selftest", r"smoketest", r"\bclass \w*Test\w*\b", r"\bGetCommandLineArgs\b",
             r"\bGetEnvironmentVariable\b", r"\bTestLog\b"]

def test_code_in(dll):
    """Every test-code pattern found in the decompiled DLL."""
    ilspy = os.path.join(os.path.expanduser("~"), ".dotnet", "tools", "ilspycmd")
    code = subprocess.run([ilspy, dll], capture_output=True, text=True, check=True).stdout
    assert "class Plugin" in code, "couldn't decompile " + dll
    return [p for p in TEST_CODE if re.search(p, code, re.I if p.islower() else 0)]

if len(sys.argv) == 3 and sys.argv[1] == "--check":   # python -I tools/package_release.py --check <dll>: only the test-code check
    found = test_code_in(sys.argv[2])
    if found: sys.exit("test code in " + sys.argv[2] + ": " + ", ".join(found))
    print("no test code in", sys.argv[2]); sys.exit(0)

plugin = open(os.path.join(R, "src/ShipPainter/Plugin.cs"), encoding="utf-8").read()
version = re.search(r'Version = "([0-9.]+)"', plugin).group(1)
csproj = open(os.path.join(R, "src/ShipPainter/ShipPainter.csproj"), encoding="utf-8").read()
assert f"<Version>{version}</Version>" in csproj, "Plugin.cs and the csproj disagree on the version"

manifest = {
    "name": "ShipPainter",
    "version_number": version,
    "website_url": "https://github.com/9-7-8/LC_ShipPainter",
    "description": "Paint the ship inside and out: colours for walls, floor, ceiling, hull, lights and parts; patterns and your own pictures as wallpaper. One paint job for the whole lobby: anyone can repaint it for everyone. Share codes.",
    "dependencies": ["BepInEx-BepInExPack-5.4.2305"],
}
assert len(manifest["description"]) <= 250, len(manifest["description"])

dll = os.path.join(R, "src/ShipPainter/bin/Release/netstandard2.1/ShipPainter.dll")
for f in (dll, os.path.join(R, "release/icon.png"), os.path.join(R, "release/README.md"), os.path.join(R, "release/CHANGELOG.md")):
    assert os.path.exists(f), f

found = test_code_in(dll)
if found: sys.exit("test code in the release DLL, not packaging: " + ", ".join(found))
print("release DLL: no test code")

out = os.path.join(R, "release", f"ShipPainter-{version}.zip")
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
    z.writestr("manifest.json", json.dumps(manifest, indent=2))
    z.write(os.path.join(R, "release/icon.png"), "icon.png")
    z.write(os.path.join(R, "release/README.md"), "README.md")
    z.write(os.path.join(R, "release/CHANGELOG.md"), "CHANGELOG.md")
    z.write(os.path.join(R, "LICENSE"), "LICENSE")
    z.write(os.path.join(R, "CREDITS.md"), "CREDITS.md")   # ShipColors' MIT notice
    z.write(dll, "plugins/ShipPainter/ShipPainter.dll")
print("PACKAGE", out, os.path.getsize(out) // 1024, "KB")
for i in zipfile.ZipFile(out).infolist(): print("  ", i.filename, i.file_size)
with zipfile.ZipFile(out) as z:
    for i in z.infolist():
        data = z.read(i).lower()
        for word in (b"is" + b"abe", b"ix" + b"ora"):
            assert word not in data and word.decode().encode("utf-16-le") not in data, (i.filename, "contains a private name")
print("no private names in the package")

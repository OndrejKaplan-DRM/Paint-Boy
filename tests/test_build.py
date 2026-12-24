"""Test sestavovacího skriptu: výpis češtiny nesmí spadnout v konzoli cp1252 (Windows CI, běh 48303388335)."""
import json
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def test_czech_output_in_cp1252_console():
    env = dict(os.environ, PYTHONIOENCODING="cp1252", PYTHONUTF8="0")
    r = subprocess.run([sys.executable, os.path.join(ROOT, "build.py"), "--version"], env=env, capture_output=True)
    assert r.returncode == 0, r.stderr.decode("utf-8", "replace")
    assert "Paint-Boy" in r.stdout.decode("utf-8", "replace")


def test_manifest_and_versions():
    """Popis pro řadu Boy má správnou verzi a tvar (smlouva 1) a verze v project.json a v projektu C# je stejná."""
    sys.path.insert(0, ROOT)
    import build
    d = json.loads(build.manifest())
    version = json.load(open(os.path.join(ROOT, "project.json"), encoding="utf-8"))["version"]
    csproj = open(os.path.join(ROOT, "src", "PaintBoy.csproj"), encoding="utf-8").read()
    assert re.search(r"<Version>(.*?)</Version>", csproj).group(1) == version
    assert (d["sada"], d["id"], d["okno"], d["verze"]) == (1, "paint-boy", "PaintBoy.exe", version)
    assert all(v["okno"] and v["argumenty"] == ["{soubor}"] and all(e.startswith(".") for e in v["pripony"]) for v in d["slovesa"])


if __name__ == "__main__":
    for t in (test_czech_output_in_cp1252_console, test_manifest_and_versions):
        t()
        print("ok   " + t.__name__)

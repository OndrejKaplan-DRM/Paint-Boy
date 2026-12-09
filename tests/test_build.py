"""Test sestavovacího skriptu: výpis češtiny nesmí spadnout v konzoli cp1252 (Windows CI, běh 48303388335)."""
import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def test_czech_output_in_cp1252_console():
    env = dict(os.environ, PYTHONIOENCODING="cp1252", PYTHONUTF8="0")
    r = subprocess.run([sys.executable, os.path.join(ROOT, "build.py"), "--version"], env=env, capture_output=True)
    assert r.returncode == 0, r.stderr.decode("utf-8", "replace")
    assert "Paint-Boy" in r.stdout.decode("utf-8", "replace")


if __name__ == "__main__":
    test_czech_output_in_cp1252_console()
    print("ok   test_czech_output_in_cp1252_console")

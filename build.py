"""Sestavení Paint-Boy: jedno exe pro .NET Framework 4.8 do dist/PaintBoy (přenosná složka) a zip.

python build.py             sestaví dist/PaintBoy a zkontroluje velikost (< 10 MB)
python build.py --test      testy jádra (Linux: Mono, Windows: přímo)
python build.py --selftest  zkouška ve skutečném okně (Linux: Xvfb + Mono) do out/selftest
python build.py --zip       zabalí dist/PaintBoy do dist/PaintBoy-win.zip
python build.py --version   verze (a zkouška výpisu češtiny)
python build.py --map       docs/MAP.md: soubory C#, řádky, účel z prvního komentáře (std map C# nezná)
Jen standardní knihovna Pythonu; potřebuje dotnet (SDK 8+) a v Linuxu mono, libgdiplus, xvfb-run.
"""
import hashlib
import json
import os
import shutil
import subprocess
import sys
import zipfile

if hasattr(sys.stdout, "reconfigure"):     # Windows konzole v cp1252 neumí „ů“ (lekce PDF-boy 2026-12-07)
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    sys.stderr.reconfigure(encoding="utf-8", errors="replace")
ROOT = os.path.dirname(os.path.abspath(__file__))
DIST = os.path.join(ROOT, "dist", "PaintBoy")
LIMIT_MB = json.load(open(os.path.join(ROOT, "project.json"), encoding="utf-8"))["budgets"]["disk_mb"]
WIN = os.name == "nt"


def run(cmd, **kw):
    print("$", " ".join(cmd), flush=True)
    return subprocess.run(cmd, cwd=ROOT, **kw).returncode


def exe(path, args=()):
    """Spustí .NET Framework program: ve Windows přímo, v Linuxu přes Mono."""
    return [path, *args] if WIN else ["mono", path, *args]


def manifest():
    """nastroj.json: šablona packaging/nastroj.json s verzí z project.json."""
    text = open(os.path.join(ROOT, "packaging", "nastroj.json"), encoding="utf-8").read()
    return text.replace("{verze}", json.load(open(os.path.join(ROOT, "project.json"), encoding="utf-8"))["version"])


def revision():
    """Z čeho se staví: zkratka commitu a jeho datum pro okno O aplikaci (git rev-parse); bez gitu prázdné."""
    try:
        sha = subprocess.run(["git", "rev-parse", "--short=7", "HEAD"], cwd=ROOT, capture_output=True, text=True, check=True).stdout.strip()
        day = subprocess.run(["git", "log", "-1", "--format=%cs"], cwd=ROOT, capture_output=True, text=True, check=True).stdout.strip()
        return f"{sha}.{day}"
    except (OSError, subprocess.CalledProcessError):
        return ""


def build():
    if run(["dotnet", "build", "src/PaintBoy.csproj", "-c", "Release", "-nologo", "-v", "q", f"-p:SourceRevisionId={revision()}"]) != 0:
        sys.exit("sestavení selhalo")
    out = os.path.join(ROOT, "src", "bin", "Release", "net48")
    shutil.rmtree(DIST, ignore_errors=True)
    os.makedirs(DIST)
    for f in ("PaintBoy.exe", "PaintBoy.exe.config"):
        shutil.copy2(os.path.join(out, f), DIST)
    shutil.copy2(os.path.join(ROOT, "LICENSE"), os.path.join(DIST, "LICENSE.txt"))
    shutil.copy2(os.path.join(ROOT, "packaging", "CTI-ME.txt"), os.path.join(DIST, "CTI-ME.txt"))
    # popis pro ostatní programy řady Boy (smlouva řady: PDF-boy docs/SADA_BOY.md)
    with open(os.path.join(DIST, "nastroj.json"), "w", encoding="utf-8", newline="\n") as f:
        f.write(manifest())
    total = sum(os.path.getsize(os.path.join(DIST, f)) for f in os.listdir(DIST))
    sums = []
    for f in sorted(os.listdir(DIST)):
        h = hashlib.sha256(open(os.path.join(DIST, f), "rb").read()).hexdigest()
        sums.append(f"{h}  {f}")
    open(os.path.join(ROOT, "dist", "SHA256SUMS"), "w").write("\n".join(sums) + "\n")
    print(f"dist/PaintBoy: {total / 1024:.0f} kB ({len(os.listdir(DIST))} souborů), mez {LIMIT_MB} MB")
    if total > LIMIT_MB * 1024 * 1024:
        sys.exit(f"PŘEKROČENA VELIKOST: {total / 1048576:.1f} MB > {LIMIT_MB} MB")


def test(args):
    if run(["dotnet", "build", "tests/PaintBoy.Tests.csproj", "-c", "Release", "-nologo", "-v", "q"]) != 0:
        sys.exit("sestavení testů selhalo")
    cmd = exe(os.path.join(ROOT, "tests", "bin", "Release", "net48", "PaintBoy.Tests.exe"), args)
    if not WIN and not os.environ.get("DISPLAY") and shutil.which("xvfb-run"):
        cmd = ["xvfb-run", "-a"] + cmd      # táhla objektů vytvářejí kurzory a ty v Mono potřebují displej
    rc = run(cmd)
    rc |= run([sys.executable, os.path.join(ROOT, "tests", "test_build.py")])
    sys.exit(rc)


def selftest():
    """Zkouška ve skutečném okně. V Linuxu pět částí najednou (každá vlastní Xvfb), ve Windows celá v jednom okně."""
    build()
    top = os.path.join(ROOT, "out", "selftest")
    shutil.rmtree(top, ignore_errors=True)
    jobs = []
    for part in [""] if WIN else ["1", "2", "3", "4", "5"]:
        out = os.path.join(top, "cast" + part) if part else top
        os.makedirs(out)
        cmd = exe(os.path.join(DIST, "PaintBoy.exe"), ["--selftest", out, "--settings", os.path.join(out, "test.ini")])
        if not WIN:
            cmd = ["xvfb-run", "-a", "-s", "-screen 0 1920x1080x24"] + cmd
        print("$", " ".join(cmd), flush=True)
        jobs.append((out, subprocess.Popen(cmd, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, env={**os.environ, "PAINTBOY_ZKOUSKA_CAST": part})))
    good, count, times = True, 0, {}
    for out, p in jobs:
        rc = p.wait(timeout=600)
        data = json.load(open(os.path.join(out, "selftest.json"), encoding="utf-8"))
        for c in data["kontroly"]:
            print(("ok    " if c["ok"] else "CHYBA ") + c["co"] + (f"  ({c['detail']})" if c["detail"] else ""))
        good, count = good and rc == 0 and data["ok"], count + len(data["kontroly"])
        times.update(data["casy"])
    print("časy:", times)
    print(f"kontrol {count}, {'všechny prošly' if good else 'NĚCO SELHALO'}")
    sys.exit(0 if good else 1)


def zip_():
    z = os.path.join(ROOT, "dist", "PaintBoy-win.zip")
    with zipfile.ZipFile(z, "w", zipfile.ZIP_DEFLATED) as f:
        for name in sorted(os.listdir(DIST)):
            f.write(os.path.join(DIST, name), os.path.join("PaintBoy", name))
    print(f"{z}: {os.path.getsize(z) / 1024:.0f} kB")


def map_():
    rows = []
    for top in ("src", "tests"):
        for dp, dns, fns in os.walk(os.path.join(ROOT, top)):
            dns[:] = [d for d in dns if d not in ("bin", "obj")]
            for fn in sorted(fns):
                if not fn.endswith((".cs", ".csproj", ".manifest")):
                    continue
                path = os.path.join(dp, fn)
                lines = open(path, encoding="utf-8-sig").read().splitlines()
                first = next((l.strip() for l in lines[:3] if l.strip().startswith(("//", "<!--"))), "")
                purpose = first.lstrip("/").replace("<!--", "").replace("-->", "").strip() or "—"
                rows.append((os.path.relpath(path, ROOT).replace(os.sep, "/"), len(lines), purpose))
    rows.sort()
    out = ["# Mapa projektu", "", "GENERATED by `python build.py --map`. Účel se bere z komentáře na prvním řádku souboru; uprav ho tam, ne tady.", "",
           "| soubor | řádků | účel |", "|---|---:|---|"]
    out += [f"| `{f}` | {n} | {p.replace('|', '/')} |" for f, n, p in rows]
    out += ["", f"Celkem {len(rows)} souborů, {sum(n for _, n, _ in rows)} řádků."]
    open(os.path.join(ROOT, "docs", "MAP.md"), "w", encoding="utf-8").write("\n".join(out) + "\n")
    print(f"docs/MAP.md: {len(rows)} souborů")


if __name__ == "__main__":
    a = sys.argv[1:]
    if "--version" in a:
        print(f"Paint-Boy {json.load(open(os.path.join(ROOT, 'project.json'), encoding='utf-8'))['version']} – sestavení, testy a zkouška okna; čeština ve výpisu (ěčřů) funguje")
    elif "--test" in a:
        test([x for x in a if x != "--test"])
    elif "--selftest" in a:
        selftest()
    elif "--map" in a:
        map_()
    else:
        build()
        if "--zip" in a:
            zip_()

# Stav Paint-Boy

## 0.1.0 (2026-12-09)

Hotové podle zadání; podrobně v `docs/FUNKCE.md`. Rozhodnutí a slepé uličky v `.std/journal.jsonl`.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI) |
|---|---|---|
| Testy jádra (16) | prošly | prošly (Windows Server, .NET 4.8.1, `out/testy.txt`) |
| Zkouška ve skutečném okně (23 kontrol) | prošla | prošla (`out/selftest/selftest.json`), i schránka a DPI v PNG |
| Snímky okna | jen orientačně (jiná písma) | `out/selftest/okno-hotovo.png`, `okno-bublina.png` – vypadají podle plánu |
| Start do 1000 ms | 341 ms do prvního vykreslení (Mono) | 297–310 ms do prvního vykreslení, proces celkem 386–418 ms (`out/start.txt`, kroky `out/start-kroky.txt`) |
| Velikost < 10 MB | složka 254 kB | exe 258 kB, zip 123 kB (`out/velikost.txt`) |

Start se zrychlil ze 590–632 ms na 297–310 ms: kontrola schránky až po vykreslení (−230 ms) a skupiny lišty voleb až při použití (−80 ms).

Neověřeno: skutečný T460 (125 %, pomalejší procesor a disk; studený start po restartu), výřez obrazovky (CI ho nezkouší), dva monitory s různým měřítkem.

## Kde začít příště

1. `CLAUDE.md` → Na začátku. Pak výsledky posledního běhu CI: `git fetch --depth=1 origin ci-results && git show FETCH_HEAD:out/stav.txt`.
2. Ondřejovy poznámky ze zkoušky 0.1.0 → `TODO.md`, rozhodnutí do deníku.

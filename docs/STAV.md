# Stav Paint-Boy

## 0.1.0 (2026-12-09)

Hotové podle zadání; podrobně v `docs/FUNKCE.md`. Rozhodnutí a slepé uličky v `.std/journal.jsonl`.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI) |
|---|---|---|
| Testy jádra (16) | prošly | viz `ci-results/out/testy.txt` |
| Zkouška ve skutečném okně (29 kontrol) | prošla | viz `ci-results/out/selftest/selftest.json` |
| Snímky okna | jen orientačně (jiná písma) | `ci-results/out/selftest/okno-*.png` |
| Start do 1000 ms | 456 ms do prvního vykreslení (Mono) | `ci-results/out/start.txt` |
| Velikost < 10 MB | exe ~0,25 MB | `ci-results/out/velikost.txt` |

Neověřeno: skutečný T460 (125 %, pomalejší disk), výřez obrazovky (CI nemá co fotit), dvojice monitorů.

## Kde začít příště

1. `CLAUDE.md` → Na začátku. Pak výsledky posledního běhu CI: `git fetch --depth=1 origin ci-results && git show FETCH_HEAD:out/stav.txt`.
2. Ondřejovy poznámky ze zkoušky 0.1.0 → `TODO.md`, rozhodnutí do deníku.

# Stav Paint-Boy

## 0.2.0 (2026-12-09)

Druhé zadání (docs/ZADANI.md) hotové; podrobně v `docs/FUNKCE.md`, změny v `CHANGELOG.md`. Rozhodnutí v `.std/journal.jsonl`.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 48346090603) |
|---|---|---|
| Testy jádra (26) | prošly | prošly (`out/testy.txt`) |
| Zkouška ve skutečném okně (43 kontrol) | prošla | prošla (`out/selftest/selftest.json`) |
| Snímky okna | jen orientačně | `okno-hotovo.png`, `okno-galerie.png`, `okno-krivka.png`, `okno-symboly.png`, `symboly.png` |
| Symboly (323 znaků ze všech záložek) | vše se vykreslí | vše se vykreslí (GDI+ dosadí náhradní písmo; ⊕ ⊖ ⊙ ∅ vyjdou menší) |
| Start do 1000 ms | 339–547 ms do prvního vykreslení (Mono, kolísá) | 313–334 ms do prvního vykreslení, proces celkem 378–401 ms (0.1: 297–310 ms) |
| Velikost < 10 MB | složka 356 kB | exe 360 kB, zip 164 kB |

Ověřené zkouškou: prohnutá šipka a táhlo prohnutí, volná křivka a táhlo řídicího bodu, zvlněná šipka, klikatice, tvary z galerie
a ruční táhlo zkosení, nadpis razítkem, značky ✓ ✗ ! ? (i v kroužku), klávesy nových nástrojů, 2 sloupce nástrojů, guma jen
na barvu 1, výplň všude, laso (díra barvou okolí, roh mimo laso zůstane), Del na kopii výběru, zvýraznění oblasti, průběžná
záloha a nalezení zálohy po pádu, 72 variant galerie s ikonou a nástrojem; Zpět všech 29 kroků vrátí čistý obrázek.

Neověřeno: skutečný T460 s 0.2.0, tisk na tiskárnu (CI netiskne), přetažení do Outlooku a Teams (CI nemá Outlook),
obnova po skutečném pádu a restartu (zkouška simuluje zálohu „spadlé“ instance), výřez obrazovky, dva monitory.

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
2. Ondřejovy poznámky ze zkoušky 0.2.0 → `TODO.md` (oddíl Teď: klávesy X/Z, které styly nadpisu nechat), rozhodnutí do deníku.
3. Mapa nových částí: nástroje vlevo `UI/ToolBox.cs`, galerie `UI/Gallery.cs` (rodiny a varianty na jednom místě, `Build()`),
   čáry s tvarem `Model/Lines.cs`, tvary a zvýraznění `Model/Figures.cs`, nadpisy `Model/Title.cs`, nástroje z galerie
   `UI/FigureTools.cs`, výběr a laso `UI/SelectTools.cs`, symboly `UI/Symbols.cs`, tisk, přetažení a obnova `UI/MainForm.Share.cs`
   a `App/Recovery.cs`.

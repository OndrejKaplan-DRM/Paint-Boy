# Pravidla pro každou sešnu (Paint-Boy)

Krátké schválně. Podrobnosti v `docs/`.

## Na začátku

1. Přečti `docs/STAV.md` (oddíl „Kde začít příště“), `TODO.md`, `.std/lessons.md` a Varování v `.std/digest.md`.
2. Nástroje v sandboxu (asi 2 min): `apt-get update && apt-get install -y mono-complete libgdiplus dotnet-sdk-8.0`.
3. `python3 <STANDARDS>/scripts/std.py session start "co dnes" --repo .` jako první příkaz sešny (STANDARDS: `github.com/OndrejKaplan-DRM/STANDARDS`,
   nebo `scripts/std.py` v uloženém skillu `sw-standardy`).

Paměť projektu je v repu: stav `docs/STAV.md`, rozhodnutí a slepé uličky `.std/journal.jsonl` (výtah `.std/digest.md`), ověřená pravidla `.std/lessons.md`.

## Kde co je

| Otázka | Soubor |
|---|---|
| Zadání doslova, výklad, rešerše | `docs/ZADANI.md`, `docs/RESERSE.md` |
| Nástroje, příkazy, klávesy | `src/UI/MainForm.Commands.cs` → `BuildCommands` (+ `MainForm.Quick.cs` → `BuildQuickCommands`; jediné místo, F1 i panel Zkratky se z něj generují), nástroje `MainForm.BuildTools` |
| Přemapování kláves | `src/UI/KeyMap.cs` (`Cmd`, vyhrazené klávesy, `keys.map`), panel `src/UI/Shortcuts.cs`; každý nástroj má příkaz `t.<id>` |
| Výstupy, samo-ukládání, Hotovo | `src/App/Output.cs` (Stažené soubory\PaintBoyOut, jména), `src/UI/MainForm.Quick.cs` (`OutTick`, `OutSaveNow`, `DoneCmd`) |
| Nastavení a jeho meze | `src/App/Settings.cs` → `Schema` (jediné místo) |
| Pixely, historie, soubory (bez okna) | `src/Core/` (`Raster`, `History` + `Doc`, `ImageIO`, `Quantize`) |
| Objekty (šipka, tvary, text, bublina…) | `src/Model/` |
| Okno, plátno, nástroje, lišty, dialogy | `src/UI/` |
| Barvy a ikony | `src/UI/Ui.cs` (`Theme`), `src/UI/Glyphs.cs` (ikony kreslené kódem) |
| Zkouška ve skutečném okně | `src/SelfTest.cs` (`--selftest SLOŽKA`), testy jádra `tests/Tests.cs` |
| Mapa souborů | `docs/MAP.md` (generuje `python build.py --map`; `std.py map` C# nezná) |

## Stavba a pravidla

- C# WinForms, `net48`, jedno exe bez cizích balíků. Mez: start < 1000 ms, složka < 10 MB (`project.json` → `budgets`, hlídá `build.py` a CI).
- Historie ukládá jen změněnou oblast a pixely „druhého stavu“ (výměna při Zpět/Znovu). **Objekt nesmí kreslit mimo `Bounds()`**,
  jinak po Zpět zůstanou zbytky – hlídá `TestObjectsStayInsideBounds`; nový objekt do toho testu přidej.
- Živý objekt (šipka, text, bublina…) je v obrázku hned jako krok historie; úpravy krok přepisují (`ObjTool.Redraw`: `Revert` → `Grow` → `Paint`).
  Dvojklik ho znovu otevře jen tehdy, když se oblasti pozdějších kroků nepřekrývají (`History.CanReopen`).
- `Raster` zamyká vždy **celý** obraz a posun počítá sám (libgdiplus v Mono zapisuje zámek podoblasti na špatné místo).
- Nový příkaz = řádek v `BuildCommands`; nový nástroj = třída v `UI/Tools.cs` nebo `UI/ObjTools.cs` + řádek v `BuildTools` + skupina voleb
  v `OptionsBar.map`; nová nastavitelná hodnota = řádek v `Settings.Schema`.
- Originál je svatý: ukládá se přes dočasný soubor (`ImageIO.Save`). Sám (samo-ukládání, Hotovo) se ukládá jen nový obrázek
  (`Doc.Path == null` nebo `Doc.AutoNamed`), otevřený soubor nikdy. Aplikace nesmí na síť.
- Repo je veřejné: žádné skutečné snímky Ondřeje, jména ani cesty. Zkušební obrázek kreslí `SelfTest.FakeScreen`.
- Deník piš při události: `std.py log dec|bug|exp|warn|win` hned po rozhodnutí, nalezené příčině nebo skončeném pokusu.
- Před commitem: `python build.py --test`, `python build.py --selftest` a `std.py check . --ratchet`.
- Sestavení a zkoušku na Windows dělá CI po pushi do `main`; výsledek ve větvi `ci-results`
  (`git fetch --depth=1 origin ci-results && git show FETCH_HEAD:out/stav.txt`, snímky `out/selftest/*.png`, start `out/start.txt`).
  Push jen dokumentů sestavení nespustí (filtr `paths`).

## Ondřej (zadavatel a jediný uživatel)

- Česky, tyká; vývojářka je Kristína (ženský rod). Rozhodnutí nabízet jako rychlé volby („1a 2b“) s doporučením. Nepochlebovat.
- Cílový stroj T460 (i5-6200U, 8 GB, 1920×1080 při 125 %). Chce rychlost, jasnost, důležité „na ráně“, zbytek v nabídkách.
- Nesnáší podbízení (vyskakovací nabídky, reklamy, widgety). Chce kompaktní text. Při zavření se má zeptat na uložení
  (pravidlo z PDF-boy); v 0.3 se nový obrázek ukládá sám do PaintBoyOut a při zavření se neptá – Ondřejova volba k tomu čeká (TODO).
- Nedávat mu technické úkoly (čísla z dialogů, měření): údaj ať ukáže aplikace sama; ptát se na to, co vidí.

## Pasti (ověřené; důkazy v deníku)

- Mono/libgdiplus: nový `Bitmap` má DPI 0 (`SetResolution(0,0)` hází) → `Raster.Dpi()`; PNG v Mono neukládá DPI (test DPI jen ve Windows).
- Mono: skrytá `ToolStripControlHost` nechá ovládací prvek viditelný → `OptionsBar.Show` skrývá i `host.Control`.
- Česká klávesnice: „+“ je na klávese 1, Ctrl+„+“ přijde jako Ctrl+D1 → `MainForm.CzechLayout()`.
- Vzhled v Mono se liší od Windows (písma, ovládací prvky): o vzhledu rozhodují snímky z CI na Windows, ne z Xvfb.

## Standardy

Projekt je připojen ke [STANDARDS](https://github.com/OndrejKaplan-DRM/STANDARDS) (skill `sw-standardy`), etapa v `project.json` (S1, typ `tool`).
`std.py session start` / `session end`; na konci každé sešny zkopíruj `.std/journal.jsonl` do `STANDARDS/denik/journal/paint-boy.jsonl`
(spojením, ne přepsáním), vygeneruj `denik/global.md`, commit a push. Podněty ke katalogu: `STANDARDS/denik/podnety/paint-boy.md`.

## Na konci

Aktualizuj `docs/STAV.md` (hlavně „Kde začít příště“) a `TODO.md`, `std.py session end "shrnutí"`, deník do STANDARDS, commit, push.

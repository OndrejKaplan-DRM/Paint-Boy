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
| Výstupy, Hotovo | `src/App/Output.cs` (Stažené soubory\PaintBoyOut, jména), `src/UI/MainForm.Quick.cs` (`OutSaveNow`, `DoneCmd`) |
| Panel vlevo × nabídka Nástroje | `MainForm.BuildTools`: `toolGroups` = všechny nástroje (nabídka), `panelGroups` = jen každodenní (panel, 1 sloupec; nahoře `EverydayTools`) |
| Údaje o obrázku dole, běh na pozadí, úklid | `UI/ImageInfo.cs` + `MainForm.Info.cs`; `MainForm.Resident.cs` + `App/Background.cs` (Run, mutex); `App/Tidy.cs` (Koš) |
| Barva pro každý nástroj, nabídka na pravé tlačítko, ikona aplikace | `MainForm.Colors.cs` (`tool.colors`), `MainForm.ObjectMenu.cs` (`ObjectActions`), `Glyphs.AppIcon` → `--make-icon src/PaintBoy.ico` |
| Průvodce (Nápověda, Shift+F1) | `UI/Tutorial.cs` (scénář), `UI/TutorialScenes.cs` (vymyšlené obrazovky a mail/chat/požadavek), `UI/TutorialView.cs` (pruh s popisem, ukazatel), `MainForm.Tutorial.cs` (okno `--tutorial`); zkouška `SelfTest08.cs` |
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
- Originál je svatý: ukládá se přes dočasný soubor (`ImageIO.Save`). Bez dialogu (Hotovo, Ctrl+S) se ukládá jen nový obrázek
  (`Doc.Path == null` nebo `Doc.AutoNamed`), otevřený soubor nikdy. Nic se neukládá samo v pozadí (0.4). Aplikace nesmí na síť.
  Úklid výstupů (0.6) dává do Koše jen soubory podle šablony jména (natrvalo jen po dotazu Windows, disk bez Koše); do registru jen hodnota Run, a jen se zapnutou
  volbou `start.windows` (zkouška používá jiné jméno hodnoty, `Autostart.ValueName`).
- Směr od 0.4: „primitivní“ – na očích jen každodenní věci, nové funkce do nabídky, galerie a kláves, ne na lištu ani panel.
- Repo je veřejné: žádné skutečné snímky Ondřeje, jména ani cesty. Zkušební obrázek kreslí `SelfTest.FakeScreen`.
- Deník piš při události: `std.py log dec|bug|exp|warn|win` hned po rozhodnutí, nalezené příčině nebo skončeném pokusu.
- Před commitem: `python build.py --test`, `python build.py --selftest` a `std.py check . --ratchet`.
- Sestavení a zkoušku na Windows dělá CI po pushi do `main`; výsledek ve větvi `ci-results`
  (`git fetch --depth=1 origin ci-results && git show FETCH_HEAD:out/stav.txt`, snímky `out/selftest/*.png`, start `out/start.txt`).
  Push jen dokumentů sestavení nespustí (filtr `paths`).

## Ondřej (zadavatel a jediný uživatel)

- Česky, tyká; vývojářka je Kristína (ženský rod). Rozhodnutí nabízet jako rychlé volby („1a 2b“) s doporučením. Nepochlebovat.
- Cílový stroj T460 (i5-6200U, 8 GB, 1920×1080 při 125 %). Chce rychlost, jasnost, důležité „na ráně“, zbytek v nabídkách.
- Nesnáší podbízení (vyskakovací nabídky, reklamy, widgety). Chce kompaktní text. Při zavření se má vždy zeptat na uložení
  (potvrdil 2026-12-10 u Paint-Boye: „ani se mě to nezeptalo, jestli chci uložit ten předešlej – to by mělo“).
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

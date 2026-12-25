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
| Průvodce (Nápověda, Shift+F1) | `UI/Tutorial.cs` (scénář `Case1`–`Case5`, délka `Tutorial.Minutes`), `UI/TutorialScenes.cs` (vymyšlené obrazovky a mail/chat/požadavek/příručka), `UI/TutorialView.cs` (pruh s popisem, ukazatel), `MainForm.Tutorial.cs` (okno `--tutorial`); zkoušky `SelfTest08.cs` (scénář v okně) a `SelfTest11.cs` (samostatný proces) |
| Ukládání, verze, Koš, zahozený obrázek | `UI/MainForm.Save.cs` (`Save`, `SaveAs`, `LossIfOver`, `SavesOver`), `App/Versions.cs` (jména `_v02.0`, pravidlo PicsVieweru), `App/Discarded.cs`, zápis na disk **jen** přes `Core/SafeFile.cs` |
| Údaje fotky (EXIF) | `Core/PhotoInfo.cs` (seznam povolených značek; náhled a MakerNote nikdy) |
| Hledání příkazů, Všechna nastavení | `UI/CommandSearch.cs` (`Synonyms` = lidová slova), `UI/AllSettings.cs` (skupiny, jména výběrů, `Hidden`) |
| Výřezy obrazovky (okno, stejné místo, odpočet, dlouhá stránka) | `UI/ScreenCapture.cs` (`TruePixels` = body monitorů i při jiném měřítku), `UI/ScrollCapture.cs` (kolečko, čekání na ustálení, `GrabHook`/`WheelHook` pro zkoušky), slepování `Core/Stitch.cs`; vstup `MainForm.HotkeyCapture` |
| Řada Boy, Odeslat do, víc oken | `App/Suite.cs` (smlouva `nastroj.json`, `StartHook` pro zkoušky), `UI/MainForm.Suite.cs`, `App/SendTo.cs`, `packaging/nastroj.json` |
| Zmenšený náhled pod 100 %, náhradní symboly | `UI/Preview.cs`, `Model/FontRuns.cs` |
| Psaní textu (kurzor, označení, slova, Zpět po slovech) | `Model/TextEdit.cs`, klávesy a myš `UI/TextTool.cs`; příkazy Zpět, Kopírovat… jdou napřed do rozepsaného textu (`MainForm.Commands.cs` → `Writing`) |
| Co se nepovedlo v pozadí | `App/Trouble.cs` (jednou do stavového řádku); schránka v držení jiného programu `ImageIO.ClipboardProblem`, `MainForm.CopyImage` vrací `false` |
| Otázky a dialogy | `UI/Dialogs.cs`: každé modální okno jen přes `Dialogs.Show` / `Ask` / `Common` (zkouška je nahrazuje `ShowHook`, `AskHook`, `CommonHook`); rozhodnutí o zavření `MainForm.ConfirmClose` |
| Nápověda F1 | `UI/Help.cs` (řádky ze skutečných příkazů, RTF; v Mono jen holý text) |
| Nastavení a jeho meze | `src/App/Settings.cs` → `Schema` (jediné místo) |
| Pixely, historie, soubory (bez okna) | `src/Core/` (`Raster`, `History` + `Doc`, `ImageIO`, `Quantize`) |
| Objekty (šipka, tvary, text, bublina…) | `src/Model/` |
| Okno, plátno, nástroje, lišty, dialogy | `src/UI/` |
| Barvy a ikony | `src/UI/Ui.cs` (`Theme`), `src/UI/Glyphs.cs` (ikony kreslené kódem) |
| Měřítko monitoru, velikosti a písma | `UI/Ui.cs` (`Ui.S`, `Ui.Use`, `Ui.List` = seznam na lištu, `BarWidth`), přestavba okna při změně `UI/MainForm.Scale.cs` (`Rescale` → `BuildUi`); nic z lišt a panelů si nedržet mimo `BuildUi` |
| Tisk | rozdělení na stránky `Core/PrintLayout.cs`, úloha a náhled `UI/MainForm.Share.cs` (`PrintJob`, `PageRoom`) |
| Výřez při otevřeném dialogu | `MainForm.HotkeyCapture` → `OpenAside`, nové okno `--shot JMÉNO` (předání přes `Discarded.Hand`); „dialog je otevřený“ = `Dialogs.Open > 0` |
| Zkouška ve skutečném okně | `src/SelfTest.cs` (`--selftest SLOŽKA`) a `SelfTest03`–`22.cs`: 12 hledání, ukládání verzí, Všechna nastavení, řada Boy, náhled a symboly, 09 otázky a dialogy, 10 myš, každý nástroj a varianta galerie, každý příkaz, náhodná práce, 11 průvodce jako proces, dlouhý běh, 4K, rozložení při 125 %, 13–14 jen v CI (prohlížeč, měřítko obrazovky), 15 skutečný pád, v CI síťový disk a Koš, 16 co se nepovedlo (záloha, držená schránka), 17 psaní textu, 18 jiné měřítko a seznamy na lištách, 19 výřez nad dialogem, 20 tisk (jen Windows, do PDF), 21 výřezy a dlouhá stránka, 22 skutečné programy řady (jen CI ručně s volbou `rada`); jeden krok pustí `PAINTBOY_ZKOUSKA_KROK=jméno metody`; testy jádra `tests/Tests*.cs` |
| Mapa souborů | `docs/MAP.md` (generuje `python build.py --map`; `std.py map` C# nezná) |

## Stavba a pravidla

- C# WinForms, `net48`, jedno exe bez cizích balíků. Mez: start < 1000 ms, složka < 10 MB (`project.json` → `budgets`, hlídá `build.py` a CI).
- Historie ukládá jen změněnou oblast a pixely „druhého stavu“ (výměna při Zpět/Znovu). **Objekt nesmí kreslit mimo `Bounds()`**
  a štětec mimo oblast svého kroku, jinak po Zpět zůstanou zbytky – hlídá `TestObjectsStayInsideBounds` (nový objekt do něj přidej)
  a zkouška všech nástrojů a variant galerie v `SelfTest10.cs` (pixely po Zpět; nová varianta v galerii se zkouší sama).
- Živý objekt (šipka, text, bublina…) je v obrázku hned jako krok historie; úpravy krok přepisují (`ObjTool.Redraw`: `Revert` → `Grow` → `Paint`).
  Dvojklik ho znovu otevře jen tehdy, když se oblasti pozdějších kroků nepřekrývají (`History.CanReopen`).
- `Raster` zamyká vždy **celý** obraz a posun počítá sám (libgdiplus v Mono zapisuje zámek podoblasti na špatné místo).
- Nový příkaz = řádek v `BuildCommands` + položka v nabídce + lidová slova v `CommandSearch.Synonyms`; nový nástroj = třída v `UI/Tools.cs` nebo `UI/ObjTools.cs` (psaní `UI/TextTool.cs`) + řádek v `BuildTools` + skupina voleb
  v `OptionsBar.map`; nová nastavitelná hodnota = řádek v `Settings.Schema`.
- Originál je svatý (Ondřej 2026-12-24: „nesmí si nic omylem přepsat nebo smazat“): Hotovo ukládá jen nový obrázek, Ctrl+S u otevřeného
  souboru zakládá vedle něj verzi `_v02.0` a dál aktualizuje jen soubor, který založil Paint-Boy (`Doc.Own`). Přepsat původní jde jen
  příkazem `saveover`; cizí obsah jde vždy nejdřív do Koše (jen když ho disk opravdu má: `Tidy.HasBin`; jinak zůstane vedle). Každý nový zápis souboru přes `SafeFile.Write`, nikdy přímo do cíle.
  Nastavení zapisuje jen změněné hodnoty (`Settings.touched`), aby si je víc oken nepřepsalo. Nic se neukládá samo v pozadí (0.4). Aplikace nesmí na síť.
  Výřez obrazovky je neuložený hned po vzniku (`Doc.Fresh`, 0.9): zavření i další výřez se zeptají; vložení ze schránky bez úprav ne.
  Úklid výstupů (0.6) dává do Koše jen soubory přesně ve tvaru šablony jména (`Tidy.Pattern`, 0.9; natrvalo jen po dotazu Windows, disk bez Koše); do registru jen hodnota Run, a jen se zapnutou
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
- CI: ruční spuštění (dispatch) na větvi zruší právě běžící sestavení `main` (`cancel-in-progress`); nejdřív počkat, až doběhne.
- Česká klávesnice: „+“ je na klávese 1, Ctrl+„+“ přijde jako Ctrl+D1 → `MainForm.CzechLayout()`.
- Vzhled v Mono se liší od Windows (písma, ovládací prvky): o vzhledu rozhodují snímky z CI na Windows, ne z Xvfb.
- Mono: rozbalovací panel s `ToolStripControlHost`, který nepatří žádnému rodiči (Zkratky, symboly u Ω), uvolnit při zavření
  (`MainForm.FreeDropDowns`); jinak ho uvolní až finalizér a ukončení spadne (zkouška pak vrátí kód 3, i když kontroly prošly).
- Časování průvodce: čekat jen přes `Wait` a `Animate` (ideální osa, animace podle času). Pevný počet kroků s `Task.Delay`
  se ve Windows protahuje o krok časovače 15,6 ms (průvodce pak trval déle, než slibovala nabídka).
- Zkouška nesmí spouštět cizí programy ani sahat na skutečnou nabídku Odeslat do: `Suite.StartHook`, `SendTo.FolderForTests`.
- Celá zkouška v Linuxu běží v pěti dílech najednou (`PAINTBOY_ZKOUSKA_CAST`, 30–65 s), ve Windows CI v jednom okně.
- WinForms: během `ShowDialog` je `Form.Enabled` dál true (zakázané je jen okno Windows) → stav dialogu brát z `Dialogs.Open`.
  `ToolStripItem.Select()` nechá tlačítko zvýrazněné natrvalo → na ukázání použít `Checked`. Seznam na liště má vlastní výchozí písmo
  a Windows v něm po změně velikosti označí text → jen `Ui.List` a `PlainLists`. Výška a mezery lišt v Mono se s měřítkem nemění.
- Rozložení při 125 % jde vyzkoušet i na 100 %: `PAINTBOY_ZKOUSKA_MERITKO=1.25` (zvětší `Ui.Scale` a písma; dělá to `SelfTest11.cs`).

## Standardy

Projekt je připojen ke [STANDARDS](https://github.com/OndrejKaplan-DRM/STANDARDS) (skill `sw-standardy`), etapa v `project.json` (S2, typ `desktop`; `std.data_safety` = zkouška ke každému scénáři ztráty dat).
`std.py session start` / `session end`; na konci každé sešny zkopíruj `.std/journal.jsonl` do `STANDARDS/denik/journal/paint-boy.jsonl`
(spojením, ne přepsáním), vygeneruj `denik/global.md`, commit a push. Podněty ke katalogu: `STANDARDS/denik/podnety/paint-boy.md`.

## Na konci

Aktualizuj `docs/STAV.md` (hlavně „Kde začít příště“) a `TODO.md`, `std.py session end "shrnutí"`, deník do STANDARDS, commit, push.

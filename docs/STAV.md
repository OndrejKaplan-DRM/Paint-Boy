# Stav Paint-Boy

## 1.3.0 (2026-12-25)

Ostré okno na monitoru s jiným měřítkem, výřez nad otevřeným dialogem a tisk dlouhých obrázků. Lišta ani panel nástrojů se nezměnily.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 51755268725, commit 2129285) |
|---|---|---|
| Testy jádra | 81 prošlo | 81 prošlo |
| Zkouška ve skutečném okně | 283/283 | 318/318 |
| Okno na monitoru s jiným měřítkem (`UI/MainForm.Scale.cs`) | přestavba na 150 % a zpět: obrázek, historie, nástroj i rozepsaný text zůstanou, po návratu na bod stejné | skutečné přepnutí obrazovky 100 → 125 %: okno se přestaví jednou, slovo „Hotovo“ 49 → 61 px, obrázek bod na bod, po návratu na bod stejné; okno přenesené ze 100 % na 125 % vypadá jako čerstvě spuštěné |
| Ctrl+PrtSc nad dialogem | druhý proces převezme výřez | skutečná klávesa, skutečný dialog a skutečné druhé okno; dialog i obrázek zůstanou |
| Tisk (`Core/PrintLayout.cs`) | rozdělení na stránky a řez v mezeře mezi řádky | tisk do PDF: 1000 × 6000 px na 5 stran, každý pruh právě jednou a stejně vysoký, strany 2 až 3 zvlášť, snímek 1920 × 1080 na jednu stranu v plném rozlišení |
| Všechna nastavení | 19 přepínačů zaškrtávátkem, popisy celé | totéž |
| Otevřít v… se skutečnými programy řady (běh 51758146589, `SelfTest22.cs`) | — | vydaný PicsViewer 1.7.1 otevřel předaný obrázek za 2,3 s, PDF-boy 0.14.6 za 0,7 s; oba novou verzi `_v02.0` s neuloženou úpravou, původní soubor beze změny |
| Start do 1000 ms | — | 474–491 ms (dva jiné běhy téhož rána 320–336 a 455–486 ms) |
| Velikost | — | zip 379 kB |

Neověřeno: dva skutečné monitory vedle sebe (CI má jeden, měřítko se přepíná), dok, skutečná tiskárna, T460, předání do skutečného OCR-boye
(soukromé repo, jeho vydání CI nestáhne).

## 1.2.0 (2026-12-25)

Psaní textu jako jinde ve Windows a program, který neřekne „hotovo“, když se to nepovedlo. Lišta ani panel nástrojů se nezměnily.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 51748000302, commit c9350b9) |
|---|---|---|
| Testy jádra | 80 prošlo | 80 prošlo |
| Zkouška ve skutečném okně | 264/264 | 292/292 |
| Psaní textu (`Model/TextEdit.cs`) | označení myší, dvojklikem, Shift+šipkami a Ctrl+A, schránka, po slovech, Zpět a Znovu po slovech, Ctrl+B a Ctrl+I | totéž, skutečná schránka |
| Schránku drží jiný program | napodobeno, okno zůstane a obrázek se uloží | skutečně držená schránka: Hotovo, Vyjmout, Vložit i Ctrl+V při psaní to řeknou, nic se neztratí |
| Skutečný pád | zabitý proces s rozdělanou prací, další spuštění ji vrátí | totéž |
| Start do 1000 ms | — | 454–497 ms (předchozí běh téhož rána 361–370 ms) |
| Velikost | — | zip 363 kB |

Osm scénářů ztráty dat podle STANDARDS 1.4 má každý svou zkoušku (`project.json` → `std.data_safety`).

Neověřeno: vzdálená plocha a správce hesel jako skuteční držitelé schránky (v CI ji drží vlastní pomocné okno), psaní textu na T460.

## 1.1.2 (2026-12-25)

Oprava ztráty dat: na síťovém disku Koš není a Windows tam „do Koše“ smažou natrvalo, bez dotazu a ohlásí úspěch.
Uložit přes původní tam proto do 1.1.1 mohlo starý obsah ztratit a napsat „je v Koši“; stejně denní úklid výstupů. Teď to Paint-Boy pozná předem
(`Tidy.HasBin`), starý obsah nechá vedle a úklid nic nesmaže.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 51714935535, commit 5c1db57) |
|---|---|---|
| Testy jádra | 69 prošlo | 69 prošlo |
| Zkouška ve skutečném okně | 252/252 | 275/275 |
| Skutečná síťová složka (UNC i jako Z:) | — | originál zůstane při Ctrl+S, po Uložit přes původní je starý obsah vedle bajt po bajtu, úklid nic nesmaže |
| Tatáž síťová složka bez opravy | — | Windows soubor smazaly natrvalo, žádné okno neukázaly |
| Svazky FAT32 a exFAT (pevný disk) | — | starý obsah opravdu v Koši (počet položek 0 → 1), úklid také (1 → 2) |
| Koš vypnutý ve Windows (`NukeOnDelete`) | — | Paint-Boy to pozná, starý obsah zůstane vedle, úklid nic nesmaže |
| Start do 1000 ms | — | 305–329 ms |
| Velikost | — | exe 794 kB, zip 353 kB |

Neověřeno: skutečná flashka (svazky FAT32 a exFAT v CI Windows hlásí jako pevný disk; výměnný pozná stejná podmínka jako síťový) a Koš
vypnutý správcem sítě (jiná hodnota v registru, v CI se nezkouší).

## 1.1.1 (2026-12-25)

Opravy, které našel pohled na snímky z Windows a dosud neověřené věci z noci. Lišta ani panel nástrojů se nezměnily.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 51713301897, commit 7628b9e) |
|---|---|---|
| Testy jádra | 69 prošlo | 69 prošlo |
| Zkouška ve skutečném okně | 252/252 | 270/270 |
| Nápověda F1 (`UI/Help.cs`) | holý text (Mono RichTextBox s více písmy padá) | zalomená na šířku okna, hledání nechá jen řádky k věci |
| Výřez, když má monitor jiné měřítko než program | — | obrazovka na chvíli přepnutá na 125 %: bez opravy snímek 1536 × 864, s ní 1920 × 1080, okno pod myší přesně a žádný jiný bod; i skutečným dialogem a pro stejné místo znovu |
| Snímek celé obrazovky na T460 (napodobených 125 %) | bez posuvníků | bez posuvníků, táhla celá |
| Nabídka Nástroje při napodobených 125 % | — | 790 px z 973 volných (dřív skoro přes celou obrazovku) |
| Start do 1000 ms | — | 365–393 ms (dva jiné běhy téže noci 454–482 ms) |
| Velikost | — | exe 788 kB, zip 350 kB |

Neověřeno: dva skutečné monitory vedle sebe (CI má jeden, měřítko se jen přepíná); dlouhá stránka ve Wordu, Outlooku, PDF-boyi, přes
vzdálenou plochu a při skutečných 125 % na T460. Okno Paint-Boye samo se na monitoru s jiným měřítkem dál jen zvětší nebo zmenší (TODO).

## 1.1.0 (2026-12-25)

Druhá část desátého zadání: výřezy obrazovky (dlouhá stránka, okno klikem, stejné místo znovu, se zpožděním) a rámeček kolem obrázku.
Lišta ani panel nástrojů se nezměnily, zvláštní výřezy jsou v Soubor → Další výřezy.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 51710408377, commit 6e92647) |
|---|---|---|
| Testy jádra | 69 prošlo | 69 prošlo |
| Zkouška ve skutečném okně | 246/246 | 259/259 |
| Slepování dlouhé stránky (`tests/Tests13.cs`) | 60 náhodných stránek a 200 formulářů se stejnými slovy: posun vždy na řádek přesně, bez překryvu nikdy špatně slepeno | totéž |
| Dlouhá stránka ve skutečném prohlížeči | — | Edge i Chrome: stránka 170 řádků s pevnou lištou a bublinou v rohu → 852 × 5111 px, každý řádek jednou a na pixel správně daleko, 4,8 a 4,5 s |
| Dlouhá stránka v okně s posuvníkem | napodobené kolečko, i zrychlující se, hluché a zaseknuté okno, Esc, mez výšky | skutečné kolečko a skutečné snímky: 3300 px bez jediného rozdílného pixelu, 4,9 s |
| Výřez okna | seznam oken napodobený | skutečný seznam oken, okraj bez stínu |
| Start do 1000 ms | — | 448–464 ms (jiné běhy téže noci 303–321, 404–422 a 452–516 ms) |
| Velikost | — | exe 772 kB, zip 345 kB |

Neověřeno: dlouhá stránka ve Wordu, Outlooku, PDF-boyi, přes vzdálenou plochu a při skutečných 125 % na T460; dva monitory s různým měřítkem.

## 1.0.0 (2026-12-25)

Desáté zadání (celá řada Boy přes noc, docs/ZADANI.md): nic omylem nepřepsat ani nesmazat, každá funkce k nalezení, rychlost, spolupráce
programů řady. Lišta ani panel nástrojů se nezměnily. Seznam změn v CHANGELOG.md.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 51707049460, commit ddaa808) |
|---|---|---|
| Testy jádra | 63 prošlo | všechny prošly |
| Zkouška ve skutečném okně | 225/225 (pět dílů najednou, 30 s) | 233/233 |
| Ztráta dat (8 bodů prověrky řady Boy) | `tests/Tests11.cs`, `SelfTest12.cs`; plný disk zvlášť na svazku 400 kB (`PAINTBOY_MALY_DISK`), s výměnou souboru i bez ní | totéž bez plného disku |
| Víc oken | nastavení a klávesy druhého okna zůstanou (`TestDataSettingsTwoWindows`) | totéž |
| Řada Boy | hledání sourozenců, předání uloženého obrázku, 12 obrázků najednou (spuštění se jen zapisuje) | totéž, navíc zástupce Odeslat do ve zkušební složce |
| Překreslení 4K snímku při zmenšení | 219 → 1,5 ms | 45,5 → 1,7 ms (jiný běh 55 → 3,5 ms), Full HD při 74 % 21 → 1,9 ms |
| Symboly, které písmo nemá | 393 dvojic, žádná chybí | 826 dvojic znak × písmo stejně velkých a na lince |
| Start do 1000 ms | — | 303–321 ms (předchozí dva běhy 404–422 a 431–466 ms) |
| Velikost | — | zip 327 kB |

Neověřeno: skutečná flashka a síťový disk, fotky HEIC (zda Windows předá datum a místo), skutečné spuštění PicsVieweru, OCR-boye a PDF-boye
z nabídky Otevřít v… na T460, skutečná nabídka Odeslat do, tisk na skutečnou tiskárnu, skutečných 125 % na T460 (zkouška jen zvětšuje měřítko).

## 0.9.1 (2026-12-18)

Deváté zadání: volby 1a 2a 3a (docs/ZADANI.md). Aplikace se pro uživatele nemění. Etapa standardů S2 (audit průměr 1,00).
Obě opravy průvodce z 0.9, které neměly vlastní kontrolu, ji mají v `SelfTest08.cs`: blokovaný vstup (myš přes
`Application.FilterMessage`, klávesy přes `MainForm.KeyForTest` → `ProcessCmdKey`, počet dialogů) a výběr nástroje z nabídky
(`Tutorial.MenuPicks`). Mutací ověřeno, že bez oprav padají. Zkouška v Linuxu 180/180, testy jádra 41/41; Windows CI 50229951215 (workflow_dispatch z větve): testy 41/41, zkouška 187/187, start 401–420 ms, zip 284 kB.

## 0.9.0 (2026-12-11)

Osmé zadání: volby 1a 2b (ikona zůstává, pátý případ průvodce) a „proveď celkovou kontrolu a podrobné testování“
(docs/ZADANI.md). Kontrola našla 12 chyb a všechny jsou opravené (seznam v CHANGELOG.md a v deníku). Vlastní automatickou kontrolu má 9 z nich;
pád při ukončení v Mono hlídá návratový kód zkoušky v Linuxu. Dvě opravy v průvodci vlastní kontrolu nemají: výběr nástroje ze
skutečné nabídky zkouška průvodce jen prochází (snímky `pruvodce-nabidka-wrong.png` a `pruvodce-nabidka-spotlight.png`)
a blokování vstupu do okna průvodce je ověřené jen pokusem se skutečnými klávesami (Xvfb, xdotool). Doplnění je v TODO.md.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 48744245572, commit 7e75c68 – z něj je sestavení ke stažení) |
|---|---|---|
| Testy jádra | 41 prošlo | 41 prošlo |
| Zkouška ve skutečném okně | 177/177 | 184/184 |
| Průvodce | 5 případů, zrychleně v okně i jako samostatný proces; naostro 132,913 s proti scénáři 132,876 s (bez okna ukazatele jsou přesuny kratší, proto ne 150 s) | scénář 150,1 s (kapitoly 7,6 / 31,5 / 24,8 / 30,8 / 27,0 / 22,4 / 6,0); proces při rychlosti 0,2: scénář 30,028 s, skutečně 30,035 s (v předchozích bězích 30,029 a 30,034 s) |
| Každý nástroj a varianta | 32 nástrojů a 136 variant (celá galerie se 73 variantami, nejsilnější čáry, směry tahu, režimy zakrytí, textu a tvarů): po Zpět žádný rozdílný pixel | totéž; každý příkaz v pěti stavech (426 spuštění) a 400 náhodných akcí bez výjimky |
| Dlouhý běh (30 kol práce) | položky nabídek 107 → 107 | GDI 107 → 107, USER 140 → 141 (v pěti bězích −1 až +1), položky nabídek 107 → 107, spravovaná paměť 1,4 → 1,7 MB, proces 54 → 54 MB (v pěti bězích −0,2 až +0,4 MB) |
| Obrázek 3840 × 2160 | — | šipka 1,5–4,2 ms na krok, zvýraznění oblasti 248–500 ms, Zpět 7,5–22 ms, barvy 312–526 ms, otočení 32–80 ms, PNG 75–156 ms (rozsah z pěti běhů) |
| Rozložení při 125 % (simulace) | — | panel 1 sloupec, 17 nástrojů, výška 802 px; lišty bez přetečení; plátno 1605 × 802 px; snímek `okno-125.png` |
| Start do 1000 ms | — | 463–514 ms; tři předchozí běhy se stejným kódem startu 303–316 ms (48742816361), 452–487 ms (48741714261) a 353–363 ms (48741027262), tři běhy 0.8.0 283–451 ms: čísla se mezi stroji CI liší víc než mezi verzemi. Na stejném stroji (Mono, střídavě 7 + 7 startů) 0.8.0 369–415 ms, medián 392; 0.9.0 368–423 ms, medián 398 |
| Velikost | — | exe 613 kB, zip 276 kB |

Neověřeno: skutečných 125 % na T460 (zkouška jen zvětšuje měřítko a písma na stroji se 100 %), průvodce naostro ve Windows
(CI ho pouští pětkrát rychleji; drží čas na 0,02 %), náhradní cesta ukládání na svazku bez výměny souboru (FAT, síťový disk),
zamčený cílový soubor jinde než v testu jádra, příkaz Otevřít složku výstupů (spouští Průzkumníka, zkouška ho vynechává),
tisk na skutečnou tiskárnu.

Změna chování, kterou má Ondřej potvrdit: otázka na uložení i u neupraveného výřezu obrazovky (volba 1 v TODO.md).

## 0.8.0 (2026-12-10)

Sedmé zadání: ikona s písmenem A a tužkou šikmo svisle, průvodce na 2 minuty (docs/ZADANI.md).

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 48657764457) |
|---|---|---|
| Testy jádra | 35 prošlo | 35 prošlo |
| Zkouška ve skutečném okně | 110/110 | 116/116 |
| Průvodce | doběhne celý zrychleně, 4 výsledky, zakrytí bez světlých px | totéž, scénář 126 s; snímky `pruvodce-*.png` i s ukazatelem |
| Panel v nízkém okně | 2 sloupce, všechny nástroje vidět (bez opravy 8 schovaných) | totéž |
| Start do 1000 ms | — | 283–292 ms |
| Velikost | — | exe 546 kB, zip 250 kB |

Neověřeno: průvodce v reálném čase na T460 (plynulost ukazatele, čitelnost pruhu při 125 %), spuštění z Nápovědy
jako samostatný proces (CI zkouší scénář uvnitř zkušebního okna).

## 0.7.0 (2026-12-10)

Volby k 0.6: 1a, 2a, 3a a nová ikona (docs/ZADANI.md, šesté zadání).

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 48641403387) |
|---|---|---|
| Testy jádra | 35 prošlo | 35 prošlo |
| Zkouška ve skutečném okně | 102/102 | 108/108 |
| Barva pro každý nástroj | šipka černá, text červený, výběr → obdélník, kapátko → text | totéž |
| Nabídka na pravé tlačítko | Do popředí přes šipku, Ctrl+Z vrátí, Smazat, Kopie vedle; u tužky nic | totéž; snímek `nabidka-objekt.png` |
| Ikona | `ikona-aplikace.png` | `ikona-aplikace.png` (16–256 px) |
| Start do 1000 ms | — | 431–442 ms |
| Velikost | — | exe 469 kB, zip 214 kB |

Neověřeno: ikona v Průzkumníku a na liště T460 (Windows si ikony pamatuje; když se ukáže stará, pomůže nová složka nebo
přejmenování exe), vlastní barvy nástrojů v delším provozu.

## 0.6.0 (2026-12-10)

Páté zadání (docs/ZADANI.md): zaoblená šipka na ráně, nejpoužívanější nahoře, údaje o obrázku dole; volby 1a, 2a + 2b.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 48626432315) |
|---|---|---|
| Testy jádra | 35 prošlo (nové: prohnutí rovné šipky, počet barev, text údajů, výběr k úklidu) | 35 prošlo |
| Zkouška ve skutečném okně | 89/89 (Run, mutex a Koš jen ve Windows) | 95/95 |
| Šipka | táhlo ohne, Zpět bez zbytků | totéž; snímek `sipka-prohnuta.png` |
| Na pozadí | schovat a ukázat | záznam v Run s --hidden, další spuštění i Ctrl+PrtSc okno ukáže, vypnutí záznam smaže |
| Úklid | mimo Windows nic nemaže | 4 staré obrázky v Koši, nový a cizí soubor zůstaly |
| Start do 1000 ms | — | 362–381 ms do prvního vykreslení |
| Velikost | — | exe 448 kB, zip 202 kB |

Neověřeno: skutečné spuštění po přihlášení do Windows (CI zkouší zápis do Run a cestu přes --hidden jen uvnitř procesu),
úklid na disku bez Koše (Windows se zeptá), panel při 125 % na T460.

## 0.5.0 (2026-12-10)

Volby 1a 2a 3a 4ab: panel, popisek a vložení při startu beze změny; ostřejší písmo; výřez obrazovky odkudkoli.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 48448495358) |
|---|---|---|
| Testy jádra | 31 prošlo | 31 prošlo |
| Zkouška ve skutečném okně | 79/79 (2 kontroly jen ve Windows) | 81/81 |
| Ostrost písma | arch `text-ostrost.png` (7 variant) | tmavých pixelů ve vzorku 0.4: 204 → teď 293 (varianta C: bez posunu půl px, lineární míchání) |
| Ctrl+PrtSc | — | klávesa zaregistrovaná, WM_HOTKEY otevře snímek celé obrazovky 1920×1080 |
| Start do 1000 ms | — | 412–434 ms do prvního vykreslení |
| Velikost | — | exe 440 kB, zip 195 kB |

Neověřeno: jak písmo vypadá na T460 při 125 % (ClearType tam nehraje roli, obrázek je bitmapa), Ctrl+PrtSc,
když je Paint-Boy schovaný na liště a v popředí je jiné okno (CI zkouší jen cestu přes WM_HOTKEY).
Snímek `okno-popisek.png`: překrývající se text vlevo nahoře je záměr zkušebního obrázku (`FakeScreen`), ne chyba.

## 0.4.0 (2026-12-10)

Kritika 0.3 z hlasovky („přeplácané, mělo to být primitivní, ubírat a schovávat“, výtah v docs/ZADANI.md) zapracovaná;
změny v `CHANGELOG.md`, popis v `docs/FUNKCE.md`.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 48442150381) |
|---|---|---|
| Testy jádra | 31 prošlo (nové: každá ikona kreslí, obrys textu nepřebije písmo) | 30 prošlo (obrys přidán po běhu) |
| Zkouška ve skutečném okně | 77/77 | 77/77; panel vlevo 1 sloupec, výška 626 px při 100 % |
| Snímky | orientačně | `okno-04.png`, `okno-popisek.png`, `ikony.png` (arch všech ikon) |
| Start do 1000 ms | — | 412–435 ms do prvního vykreslení (0.3: 362–379 ms na jiném běhu) |
| Velikost | — | exe 433 kB, zip 197 kB |

Ověřené zkouškou: panel 17 nástrojů v 1 sloupci, nabídka Nástroje má všech 37, lišta bez dvojic, paleta 32;
galerie a historie jdou po vypnutí obou znovu zapnout; klik vedle popisku a textu jen položí; H₂O² indexem;
klávesa A uprostřed mnohoúhelníku přepne; číslo kroku 32 b = kroužek 64 px a nový obrázek čísluje od 1;
po úpravě se nic neuloží samo; „Uloženo“ na plátně po Hotovo.

Neověřeno: výška panelu na T460 při 125 % (626 × 1,25 ≈ 783 px; když se nevejde, panel sám přejde na 2 sloupce),
příčina „červeného textu“ (odvozená z hlasovky: obrys barvou 2), ostrost písma.

## 0.3.0 (2026-12-09)

Třetí zadání (docs/ZADANI.md) hotové; podrobně v `docs/FUNKCE.md` (Rychlá cesta, Výstupy, Panel Zkratky), změny v `CHANGELOG.md`.

| Co | Linux (Mono 6.8 + Xvfb) | Windows (CI, běh 48376922685) |
|---|---|---|
| Testy jádra (30) | prošly | prošly |
| Zkouška ve skutečném okně (67 kontrol) | prošla | prošla, i schránka (Hotovo, vložení při startu s pořadím schránky) |
| Snímky okna | jen orientačně | `okno-zkratky.png`, `okno-vystup.png`, `okno-popisek.png`, `okno-lupa.png` – podle plánu; nápověda v hledání se ukáže |
| Start do 1000 ms | 339–489 ms (Mono kolísá; proti 0.2 na stejném stroji bez rozdílu) | 362–379 ms do prvního vykreslení, proces 429–459 ms (0.2 na jiném běhu 313–334 ms) |
| Velikost < 10 MB | složka 419 kB | exe 427 kB, zip 191 kB |

Ověřené zkouškou: 99 příkazů a nástrojů má jedinečné výchozí klávesy a žádná není vyhrazená; přemapování v panelu se uloží
do `keys.map` a hned funguje; střet (B pro šipku) vezme klávesu bublině i v nabídce; AltGr se nepřiřadí; Výchozí vše;
popisek (rámeček, bublina vpravo, rovnou se píše); lupa zvětší zdroj; Ctrl+D na živém objektu, posledním objektu a výběru;
ořez hned a návrat k šipce; Hotovo zkopíruje a uloží `PaintBoyPic-RRRRMMDD-HHMMSS.png`; samo-ukládání v pozadí do stejného
souboru; Ctrl+S bez dialogu; nový obrázek se před zavřením uloží bez otázky; ve složce výstupů nezůstane dočasný soubor;
otevřený soubor se sám nepřepíše ani Hotovem; vložení ze schránky při startu.

Neověřeno: psaní do hledání a stisk nové klávesy ve skutečném panelu ve Windows (zkouška volá panel přímo; Ondřej to uvidí sám),
Alt+1…9 bez pípnutí, skutečný T460. Z 0.2 dál: tisk na tiskárnu, přetažení do Outlooku, skutečný pád.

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

**Stav 2026-12-25 kolem 10:00 (přerušeno limitem využití).** 1.3.0 je hotová a ve vydání „průběžné“, nic není rozdělané. Zkouška „Otevřít v…“
se skutečným PicsViewerem a PDF-boyem prošla napoprvé; pouští se ručně: Actions → build → Run workflow → `rada` (takový běh nic nevydává, snímky
`out/selftest/rada-*.png`, výpis `out/rada.txt`). Pustit ji znovu, když se změní `App/Suite.cs` nebo smlouva `nastroj.json` u sourozence.
Další krok: co Ondřej nahlásí z T460; bez toho návrhy v `TODO.md`.

1. `CLAUDE.md` → Na začátku. Pak výsledky posledního běhu CI: `git fetch --depth=1 origin ci-results && git show FETCH_HEAD:out/stav.txt`.
2. 1.0 až 1.3 vznikly 24. a 25. 12. 2026 samostatně (desáté zadání: „rozhoduj ve všem za mě“). Čeká se na Ondřejovy poznámky ze zkoušky
   v provozu → `TODO.md` (oddíl Teď), rozhodnutí do deníku. Co jsem rozhodla za něj a může chtít jinak: Ctrl+S u otevřeného souboru zakládá
   `_v02.0` (nastavení `save.version`), zahozený obrázek se drží 24 hodin (`discard.keep`), údaje fotky se přenášejí (`save.info`),
   zvláštní výřezy jsou v podnabídce, Ctrl+C při psaní bez označení zkopíruje celý obrázek,
   výřez nad otevřeným dialogem jde do vlastního okna, dlouhý obrázek se tiskne na víc stran. Směr: nic nepřidávat na lištu ani do panelu; nové věci do nabídky, galerie a kláves.
   Co znamenala volba „4a“ z 2026-12-17, nevíme (předávka měla jen tři otázky).
   Kde co je z 1.0 a 1.1: tabulka v `CLAUDE.md` (řádky Ukládání, Údaje fotky, Hledání příkazů, Řada Boy, Výřezy obrazovky, Nápověda).
   Zkoušky jen pro CI zapínají proměnné `PAINTBOY_PROHLIZEC` (Edge a Chrome), `PAINTBOY_ZMENA_MERITKA=1` (přepne měřítko obrazovky a vrátí ho)
   a `PAINTBOY_DISKY` (síťová složka a svazky FAT32 a exFAT, které připraví krok v `build.yml`).
3. Kde co je z 0.9:
   - otázky a dialogy: `UI/Dialogs.cs` (`Show`, `Ask`, `Common` a jejich náhrady pro zkoušku), zavírání `MainForm.ConfirmClose`
     a `AskSave`, neuložený výřez `Doc.Fresh` (`Core/History.cs`), hlášení Hotovo `MainForm.Quick.cs` → `DoneCmd`;
   - průvodce: scénář `UI/Tutorial.cs` (`Case1`–`Case5`, čekání jen přes `Wait` a `Animate`, výběr nástroje z nabídky
     `PickFromMenu`), obrazovky `UI/TutorialScenes.cs` (souřadnice ve výřezu; co závisí na písmu, měří se při kreslení,
     viz `At[...]`), okno a blokování vstupu `MainForm.Tutorial.cs`; délka na jednom místě: `Tutorial.PlannedSeconds`, `Tutorial.Minutes`;
   - zkoušky: `SelfTest09.cs` (otázky, dialogy), `SelfTest10.cs` (myš, všechny nástroje a varianty, příkazy, náhodná práce),
     `SelfTest11.cs` (průvodce jako proces, dlouhý běh, 4K, 125 %), `tests/Tests09.cs` (poškozené soubory, nastavení, jména výstupů);
   - proměnné prostředí jen pro zkoušku: `PAINTBOY_PRUVODCE_ZKOUSKA` (rychlost průvodce, okno se samo zavře),
     `PAINTBOY_ZKOUSKA_MERITKO` (měřítko 1.25), `PAINTBOY_ZKOUSKA_JEN=rozlozeni` (druhý proces měří jen rozložení).
4. Starší mapa: panel × nabídka `MainForm.BuildTools` (`panelGroups`, `toolGroups`), klávesy `UI/KeyMap.cs` + `UI/Shortcuts.cs`,
   Hotovo a ukládání bez dialogu `UI/MainForm.Quick.cs` + `App/Output.cs`, oznámení `Canvas.Toast`, barvy nástrojů
   `MainForm.Colors.cs`, nabídka objektu `MainForm.ObjectMenu.cs`, ikona `Glyphs.AppIcon`
   (po změně `xvfb-run mono dist/PaintBoy/PaintBoy.exe --make-icon src/PaintBoy.ico`). Ostatní `docs/MAP.md`.
5. Předávka celé sešny 2026-12-09 až 2026-12-11 (0.1 až 0.9) je v projektu Claude jako `claude/PaintBoy_predavka_2026-12-11_cast1.md`
   až `_cast3.md`; číst jen při nejasnostech, pravda je tady v repu.
6. Etapa standardů je S2 (volba 3a, 2026-12-18, základna `std accept`). Zbývá D2 (cyklus start → konec, 0,93) a I5 (integrita distribuce).

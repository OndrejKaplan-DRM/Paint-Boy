# Co dál

## Teď
- [ ] Ondřej vyzkouší 1.0 na T460 v provozu. Nové v 1.0: Ctrl+S u otevřeného souboru (vznikne `_v02.0`, původní zůstane), Ctrl+F (najít příkaz),
      Ctrl+, (nastavení), Soubor → Otevřít v… (PicsViewer, OCR-boy, PDF-boy ve složce vedle), Odeslat do, víc obrázků najednou.
- [ ] Nové v 1.1 na T460: klik na okno ve výřezu, Shift+PrtSc (stejné místo), výřez se zpožděním, hlavně **výřez dlouhé stránky** ve skutečném
      Edge, Chromu, Wordu a PDF-boyi (CI ho zkouší skutečným kolečkem jen na vlastním okně s posuvníkem); rámeček kolem obrázku.
- [ ] Z 0.5–0.9 ještě nevyzkoušené na T460 (průvodce: Nápověda → Průvodce, Shift+F1): ostrost písma, Ctrl+PrtSc z jiného okna i ze schovaného Paint-Boye,
      prohnutí šipky prostředním táhlem, panel nahoře, údaje dole u palety, spouštění s Windows, barvy nástrojů,
      nabídka na pravé tlačítko, nová ikona na liště a v Průzkumníku, vejde se panel v jednom sloupci při 125 %
      (simulace v CI říká ano: 17 nástrojů, výška 802 px), plynulost ukazatele v průvodci.
- [ ] Barva textu („černě psal, vyšel červený“): Ondřej neví, jestli měl obrys barvou 2; obrys je od 0.4 tenčí. Když se to
      zopakuje, poslat snímek okna i s lištou voleb.
- [ ] Ověřit ve Windows ručně: psaní do hledání v panelu Zkratky a stisk nové klávesy v panelu, Alt+1…9 bez pípnutí.
- [ ] Z 0.2 neověřeno na T460: přetažení do Outlooku a Teams (obnova po pádu se od 1.2 zkouší v CI zabitým procesem, tisk od 1.3 tiskem do PDF).

## Další kroky (návrhy, neschválené)
- [ ] Rozdělané: „Otevřít v…“ se skutečným PicsViewerem a PDF-boyem ve Windows CI (`SelfTest22.cs`, spouští se ručně s volbou `rada`; viz STAV, Kde začít příště).
      OCR-boy má soukromé repo, jeho vydání CI nestáhne: vyzkoušet na T460.
- [ ] Shift+táhnutí u šipky rovnou do oblouku? Teď prohnutí jen prostředním táhlem (konvence Excalidraw) – zeptat se po zkoušce.
- [ ] Dva skutečné monitory s různým měřítkem a T460 v doku (CI má jeden monitor a měřítko přepíná; přestavba okna je od 1.3 v `MainForm.Scale.cs`).
- [ ] Tisk na skutečnou tiskárnu (CI tiskne do PDF): hlavně okraje a barvy.
- [ ] Ukládání do WebP (Windows nemá kodér; jen s cizí knihovnou – proti mezi 10 MB zvážit).
- [ ] Zkouška příkazu Otevřít složku výstupů (spouští Průzkumníka; v hromadné zkoušce příkazů vynechaný).
- [ ] Ukládání na skutečnou flashku (síťová složka, FAT32 a exFAT se od 1.1.2 zkouší v CI, výměnný disk tam není).
- [ ] Údaje fotky z HEIC (Windows kodek) – neověřeno, zda je předá.
- [ ] Zkouška rozložení při skutečných 125 % (teď simulace měřítka na 100 %) – stačil by snímek okna z T460.
- Zamítnuto 2026-12-10 (2c): po Hotovo nabízet obrázek k přetažení do Outlooku („každý si udělá Ctrl+A/V Ctrl+C“).

## Hotovo v 1.3.0 (2026-12-25)
- [x] Okno se na monitoru s jiným měřítkem přestaví ve správné velikosti (`UI/MainForm.Scale.cs`, `SelfTest18.cs`, v CI skutečné přepnutí měřítka `SelfTest14.cs`).
- [x] Ctrl+PrtSc nad otevřeným dialogem otevře výřez ve vlastním okně (`--shot`, `SelfTest19.cs`).
- [x] Dlouhý obrázek se tiskne na víc stran (`Core/PrintLayout.cs`, v CI skutečný tisk do PDF `SelfTest20.cs`).
- [x] Všechna nastavení: ano a ne zaškrtávátkem (dřív text „True“), celý popis pod seznamem.

## Hotovo v 1.2.0 (2026-12-25)
- [x] Psaní textu jako v editoru: označování, schránka, po slovech, Zpět po slovech, Ctrl+B a Ctrl+I (`Model/TextEdit.cs`, `SelfTest17.cs`).
- [x] Hotovo, Vyjmout a výřez neřeknou „zkopírováno“, když schránku drží jiný program; potíže v pozadí hlásí stavový řádek (`App/Trouble.cs`, `SelfTest16.cs`).
- [x] Zkouška skutečného pádu (zabitý proces) i ve Windows, osm scénářů ztráty dat podle STANDARDS 1.4 (`project.json` → `std.data_safety`).

## Hotovo v 1.1.2 (2026-12-25)
- [x] Síťový disk, flashka a vypnutý Koš: přepsaný obsah zůstane vedle, úklid tam nic nemaže (`Tidy.HasBin`, zkouška `SelfTest15.cs`).

## Hotovo v 1.1.1 (2026-12-25)
- [x] Nápověda F1 se zalamuje a jde v ní hledat (`UI/Help.cs`), přesný výřez na monitoru s jiným měřítkem, na velikost okna bez posuvníku, kratší nabídka Nástroje.

## Hotovo v 1.1.0 (2026-12-25)
- [x] Výřez dlouhé stránky (`Core/Stitch.cs`, `UI/ScrollCapture.cs`), výřez okna klikem, stejné místo znovu, výřez se zpožděním.
- [x] Rámeček kolem obrázku; vysoký obrázek se otevře na šířku; klávesy výřezu převezme další okno.

## Hotovo v 1.0.0 (2026-12-25)
- [x] Nic se nepřepíše omylem: verze `_v02.0`, Uložit přes původní přes Koš, zahozený obrázek jde den vrátit, bezpečný zápis (plný disk, zamčený
      soubor, síť), vícestránkové a 16bitové soubory, soubor změněný jiným programem, údaje fotky; víc oken si nepřepíše nastavení.
- [x] Každá funkce k nalezení: Ctrl+F, Nastavení a okno Všechna nastavení. Na lištu ani do panelu nic nepřibylo.
- [x] Řada Boy: Otevřít v…, `nastroj.json`, Odeslat do; víc obrázků najednou a nové okno.
- [x] Rychlejší náhled velkých snímků, symboly jedné velikosti (obojí z minulých návrhů).

## Hotovo v 0.9.1 (2026-12-18)
- [x] Volby k 0.9: 1a (výřez neuložený hned), 2a (průvodce 2,5 min), 3a (etapa S2, audit 1,00).
- [x] Vlastní kontroly dvou oprav průvodce (blokovaný vstup, výběr z nabídky Nástroje); bez opravy padají.

## Hotovo v 0.9.0 (2026-12-11)
- [x] Volby 1a 2b: ikona zůstává; průvodce má pátý případ (návod do příručky se zvýrazněním oblasti), 2,5 minuty.
- [x] Celková kontrola: 12 chyb nalezeno a opraveno (guma, myšlenková bublina, pixel vedle při 100 %, dočasný soubor po
      nepovedeném uložení, ukazatel průvodce u křížku, vstup do okna průvodce, hlášení Hotovo, NaN v nastavení, čas průvodce,
      položky nabídky výběru, okraj mřížky 256 barev, pád při ukončení v Mono); výřez obrazovky je neuložený hned, úklid jen podle přesného tvaru jména.
- [x] Zkoušky: otázky a dialogy, myš přes plátno, 32 nástrojů a 136 variant (celá galerie, tloušťky, směry, režimy), každý příkaz, náhodná práce, průvodce jako proces,
      dlouhý běh, 4K, 125 %, okna barev. Windows CI 48744245572: testy 41/41, zkouška 184/184, start 463–514 ms (tři běhy předtím se stejným
      kódem startu 303–316, 452–487 a 353–363 ms: rozptyl strojů CI).

## Hotovo v 0.8.0 (2026-12-10)
- [x] Průvodce na 2 minuty se 4 případy a „co dál“ (mail, chat, požadavek); ikona s A a tužkou; oprava šířky panelu v nízkém okně.
- [x] Windows CI 48657764457: testy 35/35, zkouška 116/116, start 283–292 ms.

## Hotovo v 0.7.0 (2026-12-10)
- [x] Volby 1a 2a 3a: barva pro každý nástroj, Výřez a Vložit s textem, nabídka na pravé tlačítko nad objektem; nová ikona.
- [x] Windows CI 48641403387: testy 35/35, zkouška 108/108, start 431–442 ms.

## Hotovo v 0.6.0 (2026-12-10)
- [x] Šipka a čára se prohnou prostředním táhlem; nahoře v panelu šipka, číslo, zvýrazňovač, obdélník, text; údaje
      o obrázku u palety; spouštění s Windows schovaně (volba 1a); úklid PaintBoyOut do Koše (2b, 256 dní / 256 souborů).
- [x] Windows CI 48626432315: testy 35/35, zkouška 95/95, start 362–381 ms.

## Hotovo v 0.5.0 (2026-12-10)
- [x] Volby 1a 2a 3a 4ab: ostřejší písmo (bez posunu půl px, lineární míchání), výřez obrazovky odkudkoli Ctrl+PrtSc.
- [x] Windows CI 48448495358: testy 31/31, zkouška 81/81, písmo 204 → 293 tmavých px, start 412–434 ms.

## Hotovo v 0.4.0 (2026-12-10)
- [x] Kritika 0.3 („přeplácané, ubírat a schovávat“): panel 1 sloupec, lišta bez dvojic, paleta 32, bez stínu a lupy,
      otázka na uložení vždy, opravy panelů vpravo, popisku, mnohoúhelníku a ořezu, číslo kroku, index, ikony.

## Hotovo v 0.3.0 (2026-12-09)
- [x] Panel Zkratky s přemapováním, výstupy do PaintBoyOut (PaintBoyPic-datum), samo-ukládání nových obrázků, Ctrl+S bez dialogu.
- [x] Rychlá cesta: ořez hned, lišta Rychle (červený rámeček, šipka, bublina, popisek), Hotovo (Ctrl+Enter), vložení při startu.
- [x] Lupa a Ctrl+D (volba 3ab); klávesy X = křížek a Z = zakrytí zůstávají (1a), všech 8 nadpisů (2a), obnova se ptá oknem (4a).

## Hotovo v 0.2.0 (2026-12-09)
- [x] Přetažení obrázku z okna ven, tisk s přizpůsobením na stránku, laso a křivka jako ve starém Malování, obnova po pádu (volby 2abcd).
- [x] Díra po přesunutém výběru barvou okolí (volba 3b).

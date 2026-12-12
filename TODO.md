# Co dál

## Teď
- [ ] Ondřej rozhodne tři volby k 0.9 (stačí „1a 2a 3a“):
      1. Otázka na uložení i u výřezu obrazovky, který jsi neupravil: (a) nechat nově – ptá se při zavření i před dalším
         výřezem (doporučuji), (b) vrátit původní – ptá se až po úpravě, (c) ptát se jen při zavření, další výřez starý zahodí.
      2. Průvodce s pěti případy trvá 2,5 minuty: (a) nechat (doporučuji), (b) zkrátit na 2 minuty (kratší čtení u každého případu).
      3. Etapa standardů: (a) zvednout na S2 – audit už prochází (doporučuji), (b) nechat S1.
- [ ] Ondřej vyzkouší 0.5–0.9 na T460 v provozu (průvodce: Nápověda → Průvodce, Shift+F1): ostrost písma, Ctrl+PrtSc z jiného okna i ze schovaného Paint-Boye,
      prohnutí šipky prostředním táhlem, panel nahoře, údaje dole u palety, spouštění s Windows, barvy nástrojů,
      nabídka na pravé tlačítko, nová ikona na liště a v Průzkumníku, vejde se panel v jednom sloupci při 125 %
      (simulace v CI říká ano: 17 nástrojů, výška 802 px), plynulost ukazatele v průvodci.
- [ ] Barva textu („černě psal, vyšel červený“): Ondřej neví, jestli měl obrys barvou 2; obrys je od 0.4 tenčí. Když se to
      zopakuje, poslat snímek okna i s lištou voleb.
- [ ] Ověřit ve Windows ručně: psaní do hledání v panelu Zkratky a stisk nové klávesy v panelu, Alt+1…9 bez pípnutí.
- [ ] Z 0.2 neověřeno na T460: obnova po skutečném pádu, přetažení do Outlooku a Teams, tisk na skutečnou tiskárnu.

## Další kroky (návrhy, neschválené)
- [ ] Shift+táhnutí u šipky rovnou do oblouku? Teď prohnutí jen prostředním táhlem (konvence Excalidraw) – zeptat se po zkoušce.
- [ ] Malé symboly z náhradních písem ve Windows (⊕ ⊖ ⊙ ∅) – kreslit je písmem Segoe UI Symbol, aby měly stejnou výšku.
- [ ] Zmenšený náhled při zoomu < 100 % z mezipaměti (rychlejší překreslení 4K snímků).
- [ ] Per-monitor DPI (dva monitory s jiným měřítkem); teď systémové DPI.
- [ ] Ukládání do WebP (Windows nemá kodér; jen s cizí knihovnou – proti mezi 10 MB zvážit).
- [ ] Zkouška příkazu Otevřít složku výstupů (spouští Průzkumníka; v hromadné zkoušce příkazů vynechaný).
- [ ] Průvodce: dvě opravy z 0.9 nemají vlastní kontrolu – a) nástroj mimo panel se vybírá ze skutečné nabídky Nástroje (teď jen
      snímky; kontrola počtu snímků by si jednoho chybějícího nevšimla), b) okno průvodce nereaguje na klikání a cizí klávesy
      (teď jen ruční pokus). Doplnit při příští změně `SelfTest08.cs` nebo `UI/Tutorial.cs`.
- [ ] Ukládání na svazek bez výměny souboru (FAT na flashce, síťový disk): náhradní cesta je napsaná, zkouška chybí (v CI není kde).
- [ ] Zkouška rozložení při skutečných 125 % (teď simulace měřítka na 100 %) – stačil by snímek okna z T460.
- Zamítnuto 2026-12-10 (2c): po Hotovo nabízet obrázek k přetažení do Outlooku („každý si udělá Ctrl+A/V Ctrl+C“).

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

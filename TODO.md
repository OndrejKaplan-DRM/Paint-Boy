# Co dál

## Teď
- [ ] Ondřej vyzkouší 0.5–0.8 na T460 v provozu (průvodce: Nápověda → Průvodce, Shift+F1): ostrost písma, Ctrl+PrtSc z jiného okna i ze schovaného Paint-Boye,
      prohnutí šipky prostředním táhlem, panel nahoře, údaje dole u palety, spouštění s Windows, barvy nástrojů,
      nabídka na pravé tlačítko, nová ikona na liště a v Průzkumníku, vejde se panel v jednom sloupci při 125 %.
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
- Zamítnuto 2026-12-10 (2c): po Hotovo nabízet obrázek k přetažení do Outlooku („každý si udělá Ctrl+A/V Ctrl+C“).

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

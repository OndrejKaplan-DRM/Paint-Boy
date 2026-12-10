# Co dál

## Teď
- [ ] Ondřej vyzkouší 0.4.0 na T460: panel vlevo v jednom sloupci (vejde se při 125 %?), lišta bez dvojic, otázka na uložení
      při Nový a zavření, „✓ Uloženo“ po Hotovo, číslo kroku od 1 a velikost v bodech, x² x₂ v textu, nové ikony.
- [ ] Barva textu: Ondřej psal černě a text byl červený, se žlutou to šlo – nepodařilo se zopakovat; zeptat se, co přesně dělal.
- [ ] Ondřej vyzkouší 0.5.0: je písmo teď dost ostré? Funguje Ctrl+PrtSc z jiného okna (a ze schovaného Paint-Boye)?
- [ ] Ověřit ve Windows ručně: psaní do hledání v panelu Zkratky a stisk nové klávesy v panelu, Alt+1…9 bez pípnutí.
- [ ] Z 0.2 neověřeno na T460: obnova po skutečném pádu, přetažení do Outlooku a Teams, tisk na skutečnou tiskárnu.

## Další kroky (návrhy, neschválené)
- [ ] Výřez, i když Paint-Boy vůbec neběží: spuštění s Windows schované na liště (bez ikony v oznamovací oblasti) – zeptat se.
- [ ] Hotovo jako přetažení: po Hotovo nabídnout soubor k přetažení do Outlooku (tlačítko už je na liště).
- [ ] Úklid složky PaintBoyOut: volitelně mazat výstupy starší než N dní.
- [ ] Malé symboly z náhradních písem ve Windows (⊕ ⊖ ⊙ ∅) – kreslit je písmem Segoe UI Symbol, aby měly stejnou výšku.
- [ ] Zmenšený náhled při zoomu < 100 % z mezipaměti (rychlejší překreslení 4K snímků).
- [ ] Per-monitor DPI (dva monitory s jiným měřítkem); teď systémové DPI.
- [ ] Ukládání do WebP (Windows nemá kodér; jen s cizí knihovnou – proti mezi 10 MB zvážit).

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

# Co dál

## Teď
- [ ] Ondřej vyzkouší 0.3.0 na T460: start s obrázkem ve schránce, ořez hned po puštění, lišta Rychle (Rámeček, Šipka,
      Bublina, Popisek), Hotovo (Ctrl+Enter) → Ctrl+V v Outlooku, složka Stažené soubory\PaintBoyOut, panel Zkratky (Ctrl+K)
      a přemapování klávesy, lupa (Shift+O), Ctrl+D.
- [ ] Ověřit ve Windows ručně: psaní do hledání v panelu Zkratky a stisk nové klávesy v panelu (zkouška v CI volá panel přímo,
      ne přes klávesnici), Alt+1…9 bez pípnutí, Tab jako předchozí nástroj.
- [ ] Zeptat se: nový obrázek se při zavření neptá (je uložený v PaintBoyOut) – sedí to, nebo se ptát vždy?
- [ ] Z 0.2 neověřeno na T460: obnova po skutečném pádu, přetažení do Outlooku a Teams, tisk na skutečnou tiskárnu.

## Další kroky (návrhy, neschválené)
- [ ] Globální klávesa (i když Paint-Boy neběží v popředí): výřez obrazovky rovnou do Paint-Boye (Print Screen / Ctrl+Shift+A).
- [ ] Hotovo jako přetažení: po Hotovo nabídnout soubor k přetažení do Outlooku (tlačítko už je na liště).
- [ ] Úklid složky PaintBoyOut: volitelně mazat výstupy starší než N dní.
- [ ] Malé symboly z náhradních písem ve Windows (⊕ ⊖ ⊙ ∅) – kreslit je písmem Segoe UI Symbol, aby měly stejnou výšku.
- [ ] Zmenšený náhled při zoomu < 100 % z mezipaměti (rychlejší překreslení 4K snímků).
- [ ] Per-monitor DPI (dva monitory s jiným měřítkem); teď systémové DPI.
- [ ] Ukládání do WebP (Windows nemá kodér; jen s cizí knihovnou – proti mezi 10 MB zvážit).

## Hotovo v 0.3.0 (2026-12-09)
- [x] Panel Zkratky s přemapováním, výstupy do PaintBoyOut (PaintBoyPic-datum), samo-ukládání nových obrázků, Ctrl+S bez dialogu.
- [x] Rychlá cesta: ořez hned, lišta Rychle (červený rámeček, šipka, bublina, popisek), Hotovo (Ctrl+Enter), vložení při startu.
- [x] Lupa a Ctrl+D (volba 3ab); klávesy X = křížek a Z = zakrytí zůstávají (1a), všech 8 nadpisů (2a), obnova se ptá oknem (4a).

## Hotovo v 0.2.0 (2026-12-09)
- [x] Přetažení obrázku z okna ven, tisk s přizpůsobením na stránku, laso a křivka jako ve starém Malování, obnova po pádu (volby 2abcd).
- [x] Díra po přesunutém výběru barvou okolí (volba 3b).

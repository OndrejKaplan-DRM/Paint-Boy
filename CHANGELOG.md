# Změny

## 0.2.0 – 2026-12-09

Podle druhého zadání po vyzkoušení 0.1.0 (docs/ZADANI.md, volby 2abcd a 3b).

- **Nástroje vlevo ve 2 sloupcích** (v nízkém okně 3), 30 nástrojů ve skupinách. Nové: laso (Shift+S), nadpis (Shift+T),
  prohnutá šipka (Shift+A), zvlněná šipka (W), křivka (Shift+L), vlnovka (Shift+W), tvar (Shift+R) a přímé značky
  ✓ v pořádku (V), ✗ špatně (X), ! upozornění (U), ? co je to (Q). **Zakrytí je nově Z** (dřív X), obecná značka Shift+Z.
- **Galerie vpravo nad historií** (F9): 8 rodin (šipky, čáry, tvary, hvězdy, značky, bubliny, nadpisy, rámečky),
  72 variant s náhledem. Klik na rodinu = naposledy zvolený tvar, ▾ = všechny.
- **Čáry s tvarem:** oblouk, esíčko, volná křivka se dvěma táhly (jako ve starém Malování), vlnovka, klikatice, smyčky.
  Táhla prohnutí a výšky vln, v liště míra prohnutí, výška a délka vln. Hlava šipky leží po ose i u vln; bloková šipka i do oblouku.
- **Tvary:** trojúhelník (i pravoúhlý), kosodélník, lichoběžník, kosočtverec, n-úhelník 3–16, hvězda 3–16 cípů, výbuch,
  srdce, mrak, zakroužkování od ruky, kříž; ruční táhlo mění zkosení, vrchol nebo cípy.
- **Nadpisy (experimentální):** plakát, neon, razítko, komiks, duha, 3D, páska, obrys.
- **Značky:** 12 druhů; ✓ ✗ ! ? jako tah s bílým lemem nebo v barevném kroužku; zákaz.
- **Zvýraznění oblasti:** okolí obdélníku nebo elipsy se ztmaví.
- **Paleta 48 barev** ve 3 řadách (světlé, základní, tmavé; vlevo 6 šedých). Barva 1 zůstává červená.
- **Symboly po oborech:** řecká písmena, matematika, fyzika a jednotky, chemie, lékařství, šipky, indexy, značky; naposledy použité.
  Ve Windows se vykreslí všech 323 znaků (ověřuje CI).
- **Mazání konkrétní barvy:** guma „Jen barvu 1“ (s tolerancí) a výplň „Všude“ (nahradí barvu v celém obrázku).
- **Díra po přesunutém nebo smazaném výběru se vyplní barvou okolí** (volba „barva 2“ v liště).
- **Tisk** (Ctrl+P) a náhled tisku: skutečná velikost podle DPI, velký snímek se zmenší na stránku.
- **Přetažení obrázku ven** tlačítkem na liště do Outlooku, Teams nebo složky (PNG; s výběrem jen výběr).
- **Obnova po pádu:** neuložená práce se po 30 s zálohuje do složky „obnova“ vedle nastavení; po pádu ji příští start nabídne.
- Opraveno: Del na kopii výběru (Ctrl+táhnutí) přemazal i originál.

## 0.1.0 – 2026-12-09

První verze podle zadání (docs/ZADANI.md) a rešerše (docs/RESERSE.md).

- 19 nástrojů ve sloupci vlevo: výběr, ořez, tužka, pero, fixa, zvýrazňovač, guma, výplň, kapátko, text, bublina, šipka, čára,
  obdélník, elipsa, mnohoúhelník, číslo kroku, značka, zakrytí.
- Živé objekty bez vrstev: úprava táhly do položení, dvojklik otevře znovu, když přes objekt nic nekreslíš.
- Bublina roste s textem a zalamuje; 4 tvary. Text: 10 písem, tučně, kurzíva, podklad nebo obrys, symboly.
- Historie bez pevného počtu kroků, panel s kroky, obnovení zahozené větve.
- Velikost obrázku, velikost plátna s náhledem ořezu, ořez okrajů, otočení o úhel s náhledem, DPI.
- PNG výchozí; JPG, BMP, GIF, TIFF; čtení WebP/HEIC přes Windows; schránka; výřez obrazovky.
- Paleta 16 barev + mřížka 256 barev + vlastní barva; zvýrazňovač s vlastní barvou.
- Jedno exe pro .NET Framework 4.8, nastavení přenosně vedle exe.

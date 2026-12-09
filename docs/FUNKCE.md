# Funkce Paint-Boy 0.3

Úplný seznam kláves je v aplikaci (F1 a panel **Zkratky**, Ctrl+K) a vzniká z jediného místa (`BuildCommands`, `BuildQuickCommands`
a třídy nástrojů). Klávesy si jde změnit; níže jsou výchozí. Tady je přehled podle práce.

## Rychlá cesta (0.3)

Snímek obrazovky → popisek → do mailu nebo Teams během pár vteřin:

1. Win+Shift+S (výstřižek Windows), pak spustit Paint-Boy: obrázek ze schránky se **vloží sám** (ne ten, který Paint-Boy
   sám naposledy zkopíroval). V běžícím Paint-Boyi Ctrl+V.
2. **Ořez** `C`: táhni oblast, ořízne se hned po puštění myši a vrátí se předchozí nástroj (Ctrl+Z vrátí ořez).
3. Lišta **Rychle**: **Rámeček**, **Šipka**, **Bublina** (červeně) a **Popisek** = rámeček kolem místa a vedle bublina
   s textem, jejíž ocas míří k rámečku; po tažení rámečku se rovnou píše.
4. **Hotovo** (Ctrl+Enter): položí rozdělaný objekt (i text), zkopíruje celý obrázek do schránky a nový obrázek uloží.
   Pak Ctrl+V v Outlooku nebo Teams.

## Výstupy: složka PaintBoyOut

Nový obrázek (ze schránky, výřez obrazovky, nový prázdný) ukládá Paint-Boy do **Stažené soubory\PaintBoyOut** pod jménem
**PaintBoyPic-RRRRMMDD-HHMMSS.png** (bez diakritiky a mezer; druhý ve stejné vteřině dostane `-2`). Složku vytvoří
při prvním uložení. Stažené soubory hledá podle Windows, takže funguje i přesunutá složka.

- **Samo-ukládání:** upravený nový obrázek se 1,5 s po poslední změně uloží v pozadí (vždy do stejného souboru); stavový
  řádek ukáže ✓ a jméno souboru, klik na něj otevře složku. Neupravené vložení ze schránky se samo neukládá (nezaplní složku).
- **Ctrl+S** u nového obrázku uloží hned, bez dialogu. **Uložit jako** začíná ve složce výstupů.
- **Otevřený soubor se sám nikdy nepřepíše** (ani Hotovo); ten uloží jen Ctrl+S.
- Při zavření, novém obrázku nebo otevření jiného se nový obrázek uloží sám, **bez otázky**. U otevřeného souboru se Paint-Boy ptá dál.
- Složku otevře Ctrl+Shift+E. Složku, šablonu jména (ve `{…}` je formát data a času) a všechny volby rychlosti mění
  panel Zkratky → **Výstup a rychlost**.

## Panel Zkratky (záložka nahoře, Ctrl+K, ⌨ na liště)

Seznam všech příkazů a nástrojů po skupinách (Rychlé, Nástroje, Soubor, Úpravy, Obrázek, Barvy, Zobrazení, Nápověda)
s hledáním podle názvu i klávesy. **Klik na klávesu** a stisk nové ji změní, **+** přidá další (až 3), **Del** smaže,
**Esc** zruší, **↺** vrátí výchozí, **Výchozí vše** vrátí všechno. Když nová klávesa patřila jinému příkazu, ten ji ztratí
a panel to napíše. Nejde přiřadit Ctrl+Alt (na české klávesnici AltGr píše @ { } €), Alt+písmeno (nabídky), Esc, Enter,
mezerník, šipky a Del. Vlastní klávesy se ukládají do `PaintBoy.ini` (`keys.map`, jen rozdíly proti výchozím)
a hned se ukážou v nabídkách, bublinách lišty i v nápovědě F1.

## Nové klávesy 0.3

| Klávesa | Co |
|---|---|
| Ctrl+Enter | Hotovo: položit, zkopírovat celý obrázek, uložit nový obrázek |
| Ctrl+D | kopie výběru, živého objektu nebo naposledy položeného objektu o 12 px vedle |
| Alt+1 … Alt+9 | rychlá barva 1: červená, černá, bílá, žlutá, zelená, modrá, oranžová, fialová, šedá (přebarví i živý objekt) |
| Tab | předchozí nástroj (šipka ↔ text…) |
| Shift+B | Popisek (rámeček + bublina) |
| Shift+O | Lupa |
| Ctrl+K | panel Zkratky |
| Ctrl+Shift+E | otevřít složku výstupů |

## Rozvržení okna

Nahoře nabídky (Soubor, Úpravy, Obrázek, Nástroje, Barvy, Zobrazení, **Zkratky**, Nápověda), lišta příkazů se skupinou
**Rychle** (Rámeček, Šipka, Bublina, Popisek, Hotovo) a lišta voleb zvoleného nástroje.
Vlevo nástroje ve **dvou sloupcích** po skupinách (v nízkém okně ve třech). Vpravo **galerie tvarů a značek** (F9) a pod ní
**historie kroků** (F8). Dole paleta (barva 1 a 2, **48 barev**, 256 barev, vlastní) a stavový řádek (nápověda nástroje,
poloha kurzoru, výběr, rozměr, zoom).

## Nástroje (klávesa)

| Klávesa | Nástroj | K čemu |
|---|---|---|
| S | Výběr | obdélník; táhnutí uvnitř = přesun, s Ctrl kopie; táhla = velikost; šipky po 1 px; Del smaže; otočení a překlopení |
| Shift+S | Laso | volný výběr obtažením; přesun, kopie, otočení jako u výběru; mimo obrys se nic nepřenáší |
| C | Ořez | táhni oblast, která zůstane; ořízne se hned po puštění a vrátí se předchozí nástroj (volba „ořez hned“; vypnutá = táhla, Enter) |
| K | Kapátko | levé = barva 1, pravé = barva 2, pak se vrátí předchozí nástroj |
| P | Tužka | 1 px bez vyhlazení jako ve starém Malování |
| E | Pero | hladká čára |
| M | Fixa | silná hladká čára |
| H | Zvýrazňovač | šikmá plochá špička, text pod ním zůstane čitelný, tah se nezdvojuje; vlastní barva (5 předvoleb) |
| G | Guma | maže barvou 2; režim **Jen barvu 1** smaže jen barvu 1 a podobné odstíny (tolerance) |
| F | Výplň | souvislá plocha s tolerancí; režim **Všude** nahradí barvu v celém obrázku |
| T | Text | 10 písem, tučně, kurzíva, podklad nebo obrys pro čitelnost, symboly Ω; táhnutím šířka řádku |
| Shift+T | Nadpis | výrazný styl: plakát, neon, razítko, komiks, duha, 3D, páska, obrys; barva 1 = písmo, barva 2 = obrys |
| B | Bublina | klik = kam ukazuje, táhnutí = kde je; velikost podle textu, zalamuje; zaoblená, ovál, obdélník, myšlenka |
| Shift+B | Popisek | táhni rámeček kolem místa; bublina se přidá vpravo (kde není místo, vlevo, pod, nad) a rovnou se píše; ocas míří k rámečku; táhla rámečku i bubliny |
| N | Číslo kroku | ①②③ s automatickým pořadím; číslice na klávesnici číslo změní |
| A | Šipka | plná, otevřená, oboustranná, bloková; Shift po 15°; stín |
| Shift+A | Prohnutá šipka | oblouk, esíčko nebo volná křivka se dvěma táhly; prostřední táhlo prohne |
| W | Zvlněná šipka | vlnovka, klikatice, smyčky; táhlo nad vlnou mění výšku, délka vln v liště; hlava míří po ose |
| L | Čára | plná, čárkovaná, tečkovaná |
| Shift+L | Křivka | oblouk, esíčko, **volná křivka** (dvě řídicí táhla s vodicími čarami jako ve starém Malování) |
| Shift+W | Vlnovka | vlnovka, klikatice, smyčky (podtržení „tady je chyba“) |
| R | Obdélník | obrys / plný / obrys s výplní barvou 2; zaoblené rohy; Shift = čtverec |
| O | Elipsa | totéž; Shift = kruh |
| Y | Mnohoúhelník | klikej body, klik na první uzavře, dvojklik dokončí |
| Shift+R | Tvar | trojúhelník, kosodélník, lichoběžník, kosočtverec, n-úhelník, hvězda, výbuch, srdce, mrak, zakroužkování, kříž |
| Shift+O | Lupa | táhni od místa, které chceš zvětšit, tam, kde má být kruh (klik = vedle); zvětšení 150–600 % a průměr v liště; táhla: velikost lupy, velikost výřezu (mění zvětšení), střed výřezu |
| V | ✓ Fajfka | „tohle je v pořádku“ |
| X | ✗ Křížek | „tohle je špatně“ |
| U | ! Vykřičník | „na tohle upozorňuji“ |
| Q | ? Otazník | „co je tohle?“; u všech čtyř volba **v kroužku** a velikost |
| Shift+Z | Značka | další značky: pozor, info, hvězda, zákaz a odznaky |
| Z | Zakrytí | černě (bezpečné), okolní barvou, pixelace, rozmazání |
| – | Zvýraznění oblasti | z galerie (Rámečky): okolí obdélníku nebo elipsy se ztmaví o zvolenou míru |

Pravé tlačítko kreslí barvou 2. `[` a `]` mění tloušťku (na české klávesnici klávesy `ú` a `)`). Esc položí objekt, Del ho smaže, šipky ho posunou.
Ve verzi 0.1 bylo zakrytí na X; od 0.2 je X křížek a zakrytí Z.

## Galerie tvarů a značek (vpravo, F9)

Osm rodin ve dvou sloupcích: **Šipky, Čáry, Tvary, Hvězdy, Značky, Bubliny, Nadpisy, Rámečky** (74 variant; v 0.3 přibyl popisek a lupa). Klik na rodinu
použije naposledy zvolenou variantu, šipka ▾ (nebo pravé tlačítko) ukáže všechny s náhledem. Náhledy kreslí skutečný objekt,
takže vždy odpovídají tomu, co nástroj nakreslí. Volba z galerie přepne nástroj a nastaví jeho volby (např. hlavu šipky,
tvar vlny, počet cípů); když je nástroj už zvolený, změní i právě kreslený objekt.

## Čáry s tvarem

Šipka a čára mají tvar **rovná, oblouk, esíčko, volná křivka, vlnovka, klikatice, smyčky**. U oblouku a esíčka prohne
čáru prostřední táhlo (v liště „Prohnutí“ v % délky, záporné na druhou stranu); volná křivka má dvě řídicí táhla.
U vln mění táhlo nad vlnou výšku, délku vlny nastavíš v liště. Šířka, barva, čárkování, hlavy a stín platí jako u rovné čáry.
Naposledy tažené prohnutí, výška vln a tvar volné křivky se pamatují pro další čáru.

## Mazání konkrétní barvy

Guma v režimu **Jen barvu 1** přejede přes obrázek a smaže jen barvu 1 (a odstíny v toleranci); pravé tlačítko smaže jen barvu 2.
Výplň v režimu **Všude** nahradí klepnutou barvu v celém obrázku jedním klikem.

## Symboly

Ω v liště textu, bubliny a nadpisu nebo Ctrl+Shift+O: záložky **Řecká, Matematika, Fyzika a jednotky, Chemie, Lékařství,
Šipky, Indexy, Značky** a **Naposledy** (24 posledních). Delší zápisy (SpO₂, mmol/l, ×10⁻³, SO₄²⁻) se vloží celé.

## Bez vrstev, ale upravitelné

Každý objekt (šipka, tvar, text, bublina, číslo, značka, zakrytí) je po nakreslení **živý**: táhla mění tvar, volby na liště
a barva z palety se projeví hned. Kliknutím jinam se položí. **Dvojklik** (nebo F2 = poslední objekt) ho otevře znovu,
pokud přes něj později nic nekreslíš. Jiné vrstvy nejsou.

## Historie

Zpět/Znovu bez pevného počtu kroků (mez je paměť, výchozí 768 MB; staré kroky se uvolní a panel to řekne). Panel historie
ukazuje každý krok s ikonou; klik na krok vrátí obrázek do toho stavu. Když se vrátíš a nakreslíš něco nového, staré kroky
se nezahodí natrvalo: „Obnovit zahozené kroky“ je vrátí (a nové odloží).

## Obrázek

Oříznout podle výběru, oříznout jednobarevné okraje, velikost obrázku (procenta, pixely, hladce / ostré pixely),
velikost plátna (ukotvení 3 × 3, náhled s vyšrafovaným ořezem), táhla na pravém a dolním okraji plátna, otočení 90°/180°/o úhel
s náhledem, překlopení, invertování, odstíny šedi, DPI (zapíše se do PNG).

## Soubory a snímky

Otevře PNG, JPG, BMP, GIF, TIFF, ICO a přes kodeky Windows i WebP, HEIC, JPEG XR. Ukládá PNG (výchozí, bez ztráty),
JPG, BMP, GIF (256 barev; snímky s málo barvami přesně), TIFF – vždy přes dočasný soubor. Naposledy otevřené s mazáním seznamu.
Ctrl+V vloží obrázek ze schránky (do prázdného obrázku po startu rovnou jako celý obrázek, jinak jako plovoucí výběr),
Ctrl+Shift+V jako nový obrázek, Ctrl+C bez výběru zkopíruje celý obrázek. Výřez obrazovky Ctrl+Shift+A, celá obrazovka Ctrl+Shift+F.
Přetažení souboru do okna ho otevře. Při zavření se u otevřeného souboru zeptá na uložení; nový obrázek se uloží sám do složky výstupů.

## Výběr a laso

Díra po přesunutém nebo smazaném výběru se vyplní **barvou okolí** (nejčastější barva těsně kolem výběru, u lasa kolem obrysu),
takže na šedém podkladu nezůstane bílý obdélník. V liště jde přepnout „Díra: barva 2“. Kopie výběru (Ctrl+táhnutí) a Del
zruší jen kopii.

## Ven z okna

**Tisk** (Ctrl+P) a **náhled tisku**: obrázek ve skutečné velikosti podle DPI, větší se zmenší na stránku, na šířku
se otočí sám. **Přetažení:** tlačítko se šipkou z rámečku na liště chyť a táhni do Outlooku, Teams nebo složky – přenese
obrázek (nebo výběr) jako soubor PNG; dočasné soubory starší než den se uklidí.

## Obnova po pádu

Neuložená práce se 30 s po změně zálohuje do složky `obnova` vedle nastavení (interval `recovery.sec`, 0 = vypnuto).
Po uložení, zahození nebo čistém zavření se záloha smaže. Když Paint-Boy spadne nebo se vypne počítač, příští start nabídne
zálohu otevřít (Ano), smazat (Ne) nebo nechat na příště (Zrušit). Běžící druhá instance se za pád nepovažuje.


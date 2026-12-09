# Funkce Paint-Boy 0.1

Úplný seznam kláves je v aplikaci (F1) a vzniká z jediného místa (`BuildCommands`). Tady je přehled podle práce.

## Rozvržení okna

Nahoře nabídky (Soubor, Úpravy, Obrázek, Nástroje, Barvy, Zobrazení, Nápověda), lišta příkazů a lišta voleb zvoleného nástroje.
Vlevo sloupec 19 nástrojů, vpravo historie kroků (F8), dole paleta (barva 1 a 2, 16 barev, 256 barev, vlastní) a stavový řádek
(nápověda nástroje, poloha kurzoru, výběr, rozměr, zoom).

## Nástroje (písmeno = klávesa)

| Klávesa | Nástroj | K čemu |
|---|---|---|
| S | Výběr | obdélník; táhnutí uvnitř = přesun, s Ctrl kopie; táhla = velikost; šipky po 1 px; Del smaže; otočení a překlopení výběru |
| C | Ořez | táhni oblast, která zůstane; okolí ztmavne; Enter nebo dvojklik ořízne |
| P | Tužka | 1 px bez vyhlazení jako ve starém Malování |
| E | Pero | hladká čára |
| M | Fixa | silná hladká čára |
| H | Zvýrazňovač | šikmá plochá špička, text pod ním zůstane čitelný, tah se nezdvojuje; vlastní barva (5 předvoleb) |
| G | Guma | maže barvou 2 |
| F | Výplň | s tolerancí |
| K | Kapátko | levé = barva 1, pravé = barva 2, pak se vrátí předchozí nástroj |
| T | Text | 10 písem, tučně, kurzíva, podklad nebo obrys pro čitelnost, symboly Ω; táhnutím šířka řádku |
| B | Bublina | klik = kam ukazuje, táhnutí = kde je; velikost podle textu, zalamuje; zaoblená, ovál, obdélník, myšlenka |
| A | Šipka | plná, otevřená, oboustranná, bloková; Shift po 15°; stín |
| L | Čára | plná, čárkovaná, tečkovaná |
| R | Obdélník | obrys / plný / obrys s výplní barvou 2; zaoblené rohy; Shift = čtverec |
| O | Elipsa | totéž; Shift = kruh |
| Y | Mnohoúhelník | klikej body, klik na první uzavře, dvojklik dokončí |
| N | Číslo kroku | ①②③ s automatickým pořadím; číslice na klávesnici číslo změní |
| Z | Značka | fajfka, křížek, pozor, otazník, info, hvězda |
| X | Zakrytí | černě (bezpečné), okolní barvou (smaže text na jednobarevném podkladu – pak napiš nový), pixelace, rozmazání |

Pravé tlačítko kreslí barvou 2. `[` a `]` mění tloušťku. Esc položí objekt, Del ho smaže, šipky ho posunou.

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
Přetažení souboru do okna ho otevře. Při zavření se zeptá na uložení.

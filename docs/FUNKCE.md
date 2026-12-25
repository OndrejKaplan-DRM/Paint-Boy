# Funkce Paint-Boy 1.0

Úplný seznam kláves je v aplikaci (F1 a panel **Zkratky**, Ctrl+K) a vzniká z jediného místa (`BuildCommands`, `BuildQuickCommands`
a třídy nástrojů). Klávesy si jde změnit; níže jsou výchozí. Tady je přehled podle práce.

Od 0.4 platí „ubírat a schovávat“: na očích je jen to, co se dělá pořád (panel vlevo, lišta nahoře); všechny nástroje
jsou dál v nabídce **Nástroje**, varianty v **galerii** vpravo a všechno jde najít hledáním (Ctrl+F).

## Kde co je: hledání a nastavení (1.0)

- **Ctrl+F** (Nápověda → Najít příkaz…): napiš, co chceš udělat, i lidově a bez háčků – „rozmazat“, „zmensit“, „kybl“, „razítko“,
  „dpi“. Seznam ukáže příkazy, nástroje i tvary z galerie, u každého nabídku, kde je, a klávesu; Enter ho provede. Co zrovna nejde
  (třeba Vložit s prázdnou schránkou), je šedé.
- **F1** (Nápověda → Klávesové zkratky a nápověda): všechny nástroje, příkazy a klávesy; pole nahoře nechá jen řádky k tomu, co hledáš (1.1.1).
- **Ctrl+,** (Soubor → Nastavení…): ukládání, rychlost a Windows na jedné stránce, zaškrtnutím.
- **Všechna nastavení…** (tlačítko tamtéž, nebo Soubor): každá hodnota programu ve skupinách, s hledáním, vysvětlením a výchozí
  hodnotou; změna platí hned. Změněné hodnoty jsou tučně, tlačítko **Výchozí** vrátí jednu, **Všechno na výchozí** všechny
  (vlastní klávesy, paleta a poloha okna zůstanou).

## Průvodce (0.8, pátý případ 0.9)

**Nápověda → Průvodce** (Shift+F1) otevře samostatné okno, ve kterém Paint-Boy sám za 2,5 minuty projde pět typických
případů: chyba ve formuláři pro vývojáře (mail Dr. Novákovi), návod pro kolegyni (čísla kroků, zvýrazňovač, „sem kliknout“,
chat), úprava webové stránky (rámeček, prohnutá šipka „přesunout sem“, křížek „smazat“, nabídka na pravé tlačítko,
požadavek pro správce), tabulka s chybou a rodným číslem (zvýrazňovač, šipka a text, černé zakrytí, mail ekonomce)
a návod do příručky (nastavení plné voleb → zvýraznění oblasti, čísla kroků, stránka příručky).
Ukazatel kliká na skutečná tlačítka, dole se píše popis s ikonami nástrojů a štítky kláves; nástroj, který není v panelu,
najde ve skutečné nabídce Nástroje. Mezerník = pauza, šipka → = další případ, Esc = konec (okno průvodce se zavře; po doběhnutí
ho zavře Esc nebo křížek). Dokud průvodce hraje, jiné klávesy a klikání v jeho okně nic nedělají. Průvodce nic neukládá,
nesahá na schránku ani na tvoje nastavení (běží s dočasnou kopií). Hodiny jdou podle scénáře, ne podle rychlosti počítače.

## Rychlá cesta

Snímek obrazovky → šipka a text → do mailu nebo Teams během pár vteřin:

1. Když Paint-Boy běží (klidně schovaný na liště): **Ctrl+PrtSc** z jakéhokoli okna vyfotí obrazovku, nechá táhnout oblast
   (nebo kliknout na okno) a otevře ji v Paint-Boyi. **Shift+PrtSc** vezme znovu stejné místo. Jinak Win+Shift+S (výstřižek Windows) a spustit Paint-Boy: obrázek ze schránky se **vloží sám**
   (ne ten, který Paint-Boy sám naposledy zkopíroval). V běžícím Paint-Boyi Ctrl+V.
2. **Ořez** `C`: táhni oblast, ořízne se hned po puštění myši a vrátí se předchozí nástroj (Ctrl+Z vrátí ořez).
3. Vlevo nahoře **Šipka** (A; prostřední táhlo ji prohne), **Číslo v kruhu**, **Zvýrazňovač**, **Obdélník** (R), **Text** (T);
   barva 1 je výchozí červená (jinak Alt+1). **Popisek**
   (Shift+B, galerie Bubliny) = rámeček kolem místa a vedle bublina s textem, jejíž ocas míří k rámečku.
4. **Hotovo** (Ctrl+Enter, tlačítko na liště; když schránku drží jiný program, napíše NEZKOPÍROVÁNO a obrázek aspoň uloží): položí rozdělaný objekt (i text), zkopíruje celý obrázek do schránky a nový
   obrázek uloží; vpravo dole se na 2 s ukáže „✓ Zkopírováno a uloženo“. Pak Ctrl+V v Outlooku nebo Teams.

## Výstupy: složka PaintBoyOut

Nový obrázek (ze schránky, výřez obrazovky, nový prázdný) ukládá Paint-Boy do **Stažené soubory\PaintBoyOut** pod jménem
**PaintBoyPic-RRRRMMDD-HHMMSS.png** (bez diakritiky a mezer; druhý ve stejné vteřině dostane `-2`). Složku vytvoří
při prvním uložení. Stažené soubory hledá podle Windows, takže funguje i přesunutá složka.

- **Hotovo** a **Ctrl+S** uloží nový obrázek hned, bez dialogu (pak už vždy do stejného souboru). **Uložit jako** začíná
  ve složce výstupů. Po uložení se vpravo dole na plátně krátce ukáže „✓ Uloženo“, stavový řádek „✓ Uloženo“ (do další
  změny) a dole u palety jméno, velikost souboru a složka (klik otevře složku).
- **Úklid (0.6):** jednou denně jdou obrázky nad 256 nejnovějších nebo starší než 256 dní do Koše; jen soubory přesně
  ve tvaru šablony jména (od 0.9: `PaintBoyPic-20261211-093015.png`, i s pořadím `-2`; soubor, který sis přejmenoval nebo
  který jen stejně začíná, zůstane), nikdy otevřený obrázek ani cizí soubory. Na síťovém disku a flashce úklid nic nedělá (1.1.2, není tam Koš). Vypnout v Nastavení, meze (počet a dny)
  ve Všech nastaveních.
- **Spouštění s Windows (0.6, volba):** Paint-Boy běží schovaný bez okna a bez ikony u hodin, Ctrl+PrtSc jde hned po zapnutí
  počítače. Zavření okna ho jen schová (po otázce na uložení), úplně ho ukončí Soubor → Konec; další spuštění ukáže okno.
- Nic se neukládá samo v pozadí (od 0.4). **Při zavření, novém obrázku nebo otevření jiného se Paint-Boy vždy zeptá**,
  jestli uložit; Ano u nového obrázku uloží do složky výstupů bez dialogu (otázka říká kam). Od 0.9 je **výřez obrazovky
  neuložený hned po vzniku**, takže se zeptá i na neupravený výřez (při zavření i při dalším Ctrl+PrtSc). Obrázek vložený
  ze schránky se bez úprav neptá – ve schránce zůstává. Když se uložení nepovede (plný disk, odpojená složka), okno se nezavře
  a Hotovo to řekne.
- **Otevřený soubor se nikdy nepřepíše sám (1.0).** Ctrl+S (i Ano při otázce) uloží vedle něj novou verzi: `foto.png` →
  `foto_v02.0.png`, když je obsazená, tak `_v03.0`; z otevřené verze `foto_v02.0.png` vznikne další iterace `foto_v02.1.png`. Další Ctrl+S
  aktualizuje tu verzi, kterou Paint-Boy v tomhle okně založil. Stejné pravidlo má PicsViewer. Příloha otevřená z dočasné složky (mail) a soubor ve složce
  jen pro čtení se uloží do složky výstupů. Verze úklid nemaže.
- **Soubor → Uložit přes původní…** přepíše otevřený soubor; zeptá se a starý obsah dá do Koše. Kde Koš není (síťový disk, flashka), Paint-Boy to
  pozná předem, řekne to v otázce a starý obsah nechá vedle jako `jméno_puvodni-datum` (1.1.2; „do Koše“ by tam smazalo natrvalo). Soubor s více stranami nebo snímky (TIFF, animovaný GIF) nepřepíše nikdy.
- **Změnil soubor mezitím jiný program?** Paint-Boy to při ukládání pozná a jeho obsah nejdřív odloží do Koše (kde Koš není, nechá ho vedle).
- **Vrátit zahozený obrázek (1.0):** po odpovědi Ne se obrázek drží 24 hodin (nejvýš 5 kusů) ve složce obnovy.
- **Zápis (1.0):** nový obsah vznikne celý vedle a teprve potom se soubory vymění. Plný disk, odpojená síť nebo zamčený soubor nechají původní
  soubor celý a obrázek v okně zůstane neuložený. Vyzkoušeno i na skutečně plném svazku.
- **Údaje fotky (1.0):** datum pořízení, přístroj, expozice, autor a místo se z JPG, PNG a TIFF přenesou do uloženého souboru (volba
  `save.info`). Náhled vložený ve fotce ne: ukazoval by i to, co je začerněné. Barvy fotek s vlastním profilem převádí Windows při otevření na sRGB.
- Složku otevře Ctrl+Shift+E. Složku, šablonu jména (ve `{…}` je formát data a času) a všechny volby rychlosti mění
  **Nastavení** (Ctrl+,).

## Řada Boy, víc obrázků a okna (1.0)

- **Soubor → Otevřít v…** nabídne ostatní programy řady (PicsViewer, OCR-boy, PDF-boy), když jejich složky leží vedle složky Paint-Boye
  (nebo o patro výš). Obrázek s úpravami se nejdřív uloží jako nová verze a předá se ona. Nic se neinstaluje; pravidla jsou společná
  pro celou řadu (`docs/SADA_BOY.md` v repu PDF-boy) a Paint-Boy se ostatním hlásí souborem `nastroj.json`.
- **Víc obrázků najednou:** v dialogu Otevřít, přetažením do okna nebo přes Odeslat do. První se otevře tady, další ve vlastních
  oknech (nejvýš 10 najednou).
- **Nové okno** Ctrl+Shift+N. Okna si navzájem nepřepíšou nastavení: každé zapisuje jen to, co se v něm změnilo.
- **Odeslat do:** volba v Nastavení přidá do nabídky Průzkumníka „Paint-Boy – upravit“ a zase ji odebere.

## Panel Zkratky (záložka nahoře, Ctrl+K, ⌨ na liště)

Seznam všech příkazů a nástrojů po skupinách (Nástroje, Soubor, Úpravy, Obrázek, Barvy, Zobrazení, Nápověda)
s hledáním podle názvu i klávesy. **Klik na klávesu** a stisk nové ji změní, **+** přidá další (až 3), **Del** smaže,
**Esc** zruší, **↺** vrátí výchozí, **Výchozí vše** vrátí všechno. Když nová klávesa patřila jinému příkazu, ten ji ztratí
a panel to napíše. Nejde přiřadit Ctrl+Alt (na české klávesnici AltGr píše @ { } €), Alt+písmeno (nabídky), Esc, Enter,
mezerník, šipky a Del. Vlastní klávesy se ukládají do `PaintBoy.ini` (`keys.map`, jen rozdíly proti výchozím)
a hned se ukážou v nabídkách, bublinách lišty i v nápovědě F1.

## Klávesy přidané v 0.3

| Klávesa | Co |
|---|---|
| Ctrl+Enter | Hotovo: položit, zkopírovat celý obrázek, uložit nový obrázek |
| Ctrl+D | kopie výběru, živého objektu nebo naposledy položeného objektu o 12 px vedle |
| Alt+1 … Alt+9 | rychlá barva 1: červená, černá, bílá, žlutá, zelená, modrá, oranžová, fialová, šedá (přebarví i živý objekt) |
| Tab | předchozí nástroj (šipka ↔ text…) |
| Shift+B | Popisek (rámeček + bublina) |
| Ctrl+K | panel Zkratky |
| Ctrl+Shift+E | otevřít složku výstupů |
| Ctrl+F, Ctrl+, | (1.0) najít příkaz, nastavení |
| Ctrl+Shift+N | (1.0) nové okno |
| Ctrl+PrtSc | (0.5) výřez obrazovky odkudkoli – klávesa platí v celých Windows, dokud Paint-Boy běží |
| Shift+PrtSc | (1.1) poslední výřez znovu, stejné místo, bez vybírání – taky odkudkoli |

## Rozvržení okna

Nahoře nabídky (Soubor, Úpravy, Obrázek, Nástroje, Barvy, Zobrazení, **Zkratky**, Nápověda), lišta příkazů (nový, otevřít,
uložit, přetáhnout, **Výřez**, **Vložit** (obě s textem od 0.7), kopírovat, zpět, znovu, **Hotovo**, zoom, historie) a lišta voleb zvoleného nástroje.
Vlevo nástroje v **jednom sloupci** (v nízkém okně ve dvou): Výběr, Ořez · **Šipka, Číslo, Zvýrazňovač, Obdélník, Text**
(nejpoužívanější, 0.6) · Tužka, Guma, Výplň, Kapátko · Nadpis, Bublina, Čára, Elipsa · Značka, Zakrytí. Ostatní nástroje (laso, pero, fixa,
zahnuté a zvlněné čáry, mnohoúhelník, tvary, popisek, zvýraznění oblasti, jednotlivé značky) jsou v nabídce Nástroje,
v galerii a na klávesách. Vpravo **galerie tvarů a značek** (F9) a pod ní **historie kroků** (F8). Dole paleta
(barva 1 a 2, **32 barev ve 2 řadách**, 256 barev, vlastní barva) a vedle ní **údaje o obrázku** (0.6): rozměr v px, DPI,
velikost při tisku, počet barev, jméno, velikost souboru a složka; klik na první řádek otevře Vlastnosti, na druhý složku.
Stavový řádek: nápověda nástroje, ✓ Uloženo, poloha kurzoru, výběr, zoom.

**Barvy (0.7):** každý nástroj si pamatuje svou barvu 1 (jako Greenshot a Snagit) – šipka, rámeček a text zůstanou červené,
i když tužka kreslí černě; nový nástroj začíná výchozí červenou. Výběr, ořez, kapátko a guma vlastní barvu nemají: barva
zvolená v nich přejde na nástroj zvolený potom (kapátko vrací nabranou barvu nástroji, ze kterého přišlo). Zvýrazňovač má
svou žlutou. Barva 2 je společná. Jedna barva pro všechny: `color.pertool = false` v `PaintBoy.ini`.

**Pravé tlačítko na objektu (0.7):** u výběru a nástrojů objektů ukáže nad šipkou, rámečkem, textem, číslem… nabídku
**Upravit**, **Kopie vedle** (Ctrl+D), **Do popředí**, **Smazat** (Del). Objekty jsou v obrázku jako pixely (bez vrstev):
Do popředí objekt nakreslí znovu navrch (Ctrl+Z vrátí), Upravit a Smazat jdou u objektu, přes který se pak nic nekreslilo.
U tužky, gumy, výplně a kapátka je pravé tlačítko dál barva 2.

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
| T | Text | 10 písem, tučně (Ctrl+B), kurzíva (Ctrl+I), označování a schránka jako v editoru (1.2), podklad nebo obrys pro čitelnost, symboly Ω, horní a dolní index (x² x₂: H₂O, m²); táhnutím šířka řádku; klik vedle text jen položí |
| Shift+T | Nadpis | výrazný styl: plakát, neon, razítko, komiks, duha, 3D, páska, obrys; barva 1 = písmo, barva 2 = obrys |
| B | Bublina | klik = kam ukazuje, táhnutí = kde je; velikost podle textu, zalamuje; zaoblená, ovál, obdélník, myšlenka |
| Shift+B | Popisek | táhni rámeček kolem místa; bublina se přidá vpravo (kde není místo, vlevo, pod, nad) a rovnou se píše; ocas míří k rámečku; táhla rámečku i bubliny |
| N | Číslo kroku | ①②③ s automatickým pořadím, u každého obrázku od 1 (↺ Od 1 v liště); velikost v bodech jako písmo; číslice na klávesnici číslo změní |
| A | Šipka | plná, otevřená, oboustranná, bloková; Shift po 15° |
| Shift+A | Prohnutá šipka | oblouk, esíčko nebo volná křivka se dvěma táhly; prostřední táhlo prohne |
| W | Zvlněná šipka | vlnovka, klikatice, smyčky; táhlo nad vlnou mění výšku, délka vln v liště; hlava míří po ose |
| L | Čára | plná, čárkovaná, tečkovaná |
| Shift+L | Křivka | oblouk, esíčko, **volná křivka** (dvě řídicí táhla s vodicími čarami jako ve starém Malování) |
| Shift+W | Vlnovka | vlnovka, klikatice, smyčky (podtržení „tady je chyba“) |
| R | Obdélník | obrys / plný / obrys s výplní barvou 2; zaoblené rohy; Shift = čtverec |
| O | Elipsa | totéž; Shift = kruh |
| Y | Mnohoúhelník | klikej body, klik na první uzavře, dvojklik dokončí |
| Shift+R | Tvar | trojúhelník, kosodélník, lichoběžník, kosočtverec, n-úhelník, hvězda, výbuch, srdce, mrak, zakroužkování, kříž |
| V | ✓ Fajfka | „tohle je v pořádku“ |
| X | ✗ Křížek | „tohle je špatně“ |
| U | ! Vykřičník | „na tohle upozorňuji“ |
| Q | ? Otazník | „co je tohle?“; u všech čtyř volba **v kroužku** a velikost |
| Shift+Z | Značka | další značky: pozor, info, hvězda, zákaz a odznaky |
| Z | Zakrytí | černě (bezpečné), okolní barvou, pixelace, rozmazání |
| – | Zvýraznění oblasti | z nabídky Nástroje (u rámečků) nebo z galerie (Rámečky): okolí obdélníku nebo elipsy se ztmaví o zvolenou míru |

Pravé tlačítko kreslí barvou 2. `[` a `]` mění tloušťku (na české klávesnici klávesy `ú` a `)`). Esc položí objekt, Del ho smaže, šipky ho posunou.
Ve verzi 0.1 bylo zakrytí na X; od 0.2 je X křížek a zakrytí Z.

## Galerie tvarů a značek (vpravo, F9)

Osm rodin ve dvou sloupcích: **Šipky, Čáry, Tvary, Hvězdy, Značky, Bubliny, Nadpisy, Rámečky** (73 variant; v 0.3 přibyl popisek). Klik na rodinu
použije naposledy zvolenou variantu, šipka ▾ (nebo pravé tlačítko) ukáže všechny s náhledem. Náhledy kreslí skutečný objekt,
takže vždy odpovídají tomu, co nástroj nakreslí. Volba z galerie přepne nástroj a nastaví jeho volby (např. hlavu šipky,
tvar vlny, počet cípů); když je nástroj už zvolený, změní i právě kreslený objekt.

## Čáry s tvarem

**Rovná šipka i čára mají uprostřed táhlo (0.6):** tažením se prohne do oblouku, vrácením na přímku je zase rovná
(táhlo se ukáže u čar delších než 30 px). Další tvary jsou v galerii a nabídce:
šipka a čára mají tvar **rovná, oblouk, esíčko, volná křivka, vlnovka, klikatice, smyčky**. U oblouku a esíčka prohne
čáru prostřední táhlo (v liště „Prohnutí“ v % délky, záporné na druhou stranu); volná křivka má dvě řídicí táhla.
U vln mění táhlo nad vlnou výšku, délku vlny nastavíš v liště. Šířka, barva, čárkování a hlavy platí jako u rovné čáry.
Naposledy tažené prohnutí, výška vln a tvar volné křivky se pamatují pro další čáru.

## Mazání konkrétní barvy

Guma v režimu **Jen barvu 1** přejede přes obrázek a smaže jen barvu 1 (a odstíny v toleranci); pravé tlačítko smaže jen barvu 2.
Výplň v režimu **Všude** nahradí klepnutou barvu v celém obrázku jedním klikem.

## Symboly

Ω v liště textu, bubliny a nadpisu nebo Ctrl+Shift+O: záložky **Řecká, Matematika, Fyzika a jednotky, Chemie, Lékařství,
Šipky, Indexy, Značky** a **Naposledy** (24 posledních). Delší zápisy (SpO₂, mmol/l, ×10⁻³, SO₄²⁻) se vloží celé.
Co zvolené písmo nemá (⊕ ⊖ ✓ → a další), se od 1.0 kreslí písmem Segoe UI Symbol, zmenšeným na výšku velkých písmen a na stejné lince.

## Psaní textu (1.2)

Platí pro Text, Bublinu, Popisek i Nadpis, dokud se píše. Bez označení a mimo psaní mají klávesy svůj obvyklý význam.

| Co | Jak |
|---|---|
| Označit | tažení myší, dvojklik slovo, Shift+šipky, Shift+Home a End, Ctrl+A všechno; psaní, Backspace, Delete a vložení označené nahradí |
| Schránka | Ctrl+C, Ctrl+X, Ctrl+V (z Wordu a Excelu vezme text, ne obrázek); Ctrl+C **bez označení** text položí a zkopíruje celý obrázek |
| Po slovech | Ctrl+šipky, Ctrl+Shift+šipky, Ctrl+Backspace, Ctrl+Delete; Ctrl+Home a End na začátek a konec |
| Zpět a Znovu | Ctrl+Z a Ctrl+Y po slovech; prázdný text se dalším Ctrl+Z jen zavře; po položení vrací Ctrl+Z celý text najednou |
| Písmo | Ctrl+B tučně, Ctrl+I kurzíva (platí pro celý text a pro příští) |
| Pravé tlačítko | Vyjmout, Kopírovat, Vložit, Označit všechen text a pod čárou kopie a smazání objektu |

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
s náhledem, překlopení, invertování, odstíny šedi, DPI (zapíše se do PNG). **Rámeček kolem obrázku** (1.1): tloušťka 1–200 px,
barva šedá, černá, bílá, barva 1 nebo 2; obrázek o něj povyroste, nic se nezakryje.

## Soubory a snímky

Otevře PNG, JPG, BMP, GIF, TIFF, ICO a přes kodeky Windows i WebP, HEIC, JPEG XR. Ukládá PNG (výchozí, bez ztráty),
JPG, BMP, GIF (256 barev; snímky s málo barvami přesně), TIFF – vždy přes dočasný soubor. Naposledy otevřené s mazáním seznamu.
Ctrl+V vloží obrázek ze schránky (do prázdného obrázku po startu rovnou jako celý obrázek, jinak jako plovoucí výběr),
Ctrl+Shift+V jako nový obrázek, Ctrl+C bez výběru zkopíruje celý obrázek. Výřez obrazovky Ctrl+Shift+A, celá obrazovka Ctrl+Shift+F.
**Ve výřezu (1.1):** tažení = oblast, klik = okno pod myší (zvýrazní se, bere se bez stínu), klik mimo okna nebo M = celý monitor,
Enter = všechny monitory, Esc nebo pravé tlačítko = zrušit. **Výřez se zpožděním** odpočítá 3 s (Všechna nastavení, `capture.timer`), aby šla
vyfotit otevřená nabídka; klik na odpočet ho zruší. **Zopakovat poslední výřez** (Shift+PrtSc) vezme stejné místo bez vybírání;
když ten monitor už není připojený, řekne to a obrázek nechá být. Na každém monitoru se fotí v jeho skutečných
bodech, i když má jiné měřítko než ten, na kterém Paint-Boy běží (1.1.1). Všechny zvláštní výřezy jsou v Soubor → **Další výřezy**.
**Ctrl+PrtSc nad otevřeným dialogem (1.3)** – třeba uprostřed Uložit jako: výřez se otevře ve vlastním okně Paint-Boye, dialog i rozdělaný
obrázek zůstanou, jak byly. Kdyby okno spustit nešlo, výřez je ve schránce a stavový řádek to řekne.

**Víc monitorů (1.3):** po přesunu na monitor s jiným měřítkem (nebo po jeho změně ve Windows) se okno samo přestaví v jeho velikosti, takže
písmo i kresba jsou ostré. Obrázek, historie, nástroj, zoom i rozepsaný text zůstanou. S otevřeným dialogem a během průvodce počká, až skončí.

**Výřez dlouhé stránky (1.1):** posuň stránku na začátek, Soubor → Další výřezy → Výřez dlouhé stránky, táhni přes obsah (bez posuvníku)
a pusť. Paint-Boy posouvá kolečkem dolů, počká, až se stránka ustálí, a snímky slepí podle shodných řádků; pevná lišta nahoře, patička,
posuvník a bublina chatu se neopakují. Dost = konec stránky, Esc, pohyb myší nebo výška 20 000 px (`capture.long`); hotová část zůstane vždy
a stavový řádek řekne, proč skončil. Meze: stránky, které se při posouvání mění (video přes celou šířku, tabulka s úplně stejnými řádky),
nemusí navázat; obsah, který se načítá až při posunutí, může chybět, když se nenačte do 1,6 s.
Přetažení souboru do okna ho otevře. Při zavření se Paint-Boy u každého neuloženého obrázku zeptá (viz Rychlá cesta).

## Výběr a laso

Díra po přesunutém nebo smazaném výběru se vyplní **barvou okolí** (nejčastější barva těsně kolem výběru, u lasa kolem obrysu),
takže na šedém podkladu nezůstane bílý obdélník. V liště jde přepnout „Díra: barva 2“. Kopie výběru (Ctrl+táhnutí) a Del
zruší jen kopii.

## Ven z okna

**Tisk** (Ctrl+P) a **náhled tisku**: obrázek ve skutečné velikosti podle DPI, větší se zmenší na šířku stránky (okraj 1,27 cm), na šířku
se otočí sám. **Dlouhý obrázek (1.3)** – hlavně výřez dlouhé stránky – se rozdělí na víc stran, když by se kvůli výšce musel zmenšit pod 60 %;
řízne se v nejklidnějším místě poslední pětiny stránky (mezera mezi řádky, linka tabulky), nic nechybí a nic není dvakrát. V dialogu tisku
jde vybrat rozsah stran, náhled ukáže až šest stran najednou. S výběrem se tiskne jen výběr. **Přetažení:** tlačítko se šipkou z rámečku na liště chyť a táhni do Outlooku, Teams nebo složky – přenese
obrázek (nebo výběr) jako soubor PNG; dočasné soubory starší než den se uklidí.

## Obnova po pádu

Neuložená práce se 30 s po změně zálohuje do složky `obnova` vedle nastavení (interval `recovery.sec`, 0 = vypnuto).
Po uložení, zahození nebo čistém zavření se záloha smaže. Když Paint-Boy spadne nebo se vypne počítač, příští start nabídne
zálohu otevřít (Ano), smazat (Ne) nebo nechat na příště (Zrušit). Běžící druhá instance se za pád nepovažuje.


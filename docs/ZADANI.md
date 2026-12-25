# Zadání Paint-Boy (doslova) a upřesnění

## 2026-12-09 12:47 – první zadání od Ondřeje

> Ahoj Kristíno, chci od tebe primitivní a rychlý nástroj:
>
> Dávám ti plnou vládu nad repozitářem:
> https://github.com/OndrejKaplan-DRM/Paint-Boy
>
> Simple and basic drawing in the style of the old Paintbrush program from MS Windows
>
> Primitivní nástroj na rychlé malování a kresby - editaci screenshotů: přidávání šipek, bublin s komentáři
>
> -přednost rychlý, intuitivní a jasný
> -možnost přehledné undo/redo do kroků nazpátek
> -podporované formáty: všechny základní - defaultně bezeztrátové png
> -možnost volby velikosti před i po malování (znázorní místo ořezu), rozlišení obrázku
> -základní tranformace, otočení celého obrázku nebo části
> -možnost ořezu, výřezu, kopírování a přesouvání oblasti
> -velikost bubliny se udělá podle velikosti komentáře
> -žádné další vrsty
> -10 druhů fontů/kurzíva/bold/vložit symbol
> -defaultně 256 barev a základná pracovní paleta s 16ti předvybranými barvami
> -možnost kreslení jednoduchých tvarů (duté, plné) - předpokládej hlavně různé šipky, značky, rámečky, kroužky, komentáře, čáry, škrtance, přepisy, případně primitivní retuž
> -kreslení myší (tužka, pero, fixa, zvýrazňovač), všechny 2D základní tvary
>
> Cíl: Má jít o staré "hloupé" kreslení upravené tak, aby bylo rychlé a efektivní zejména pro usecase, náběhnutí do 1000 ms, portable, velikost na disku do 10 MB. Možnost sofistikovaných funkcí - více uložené
> Snadná práce se screenshoty
>
> Ve stylu našich ostatních aplikací řady "Boy", panely Soubor... nahoře, 1 -2 pásy ikonek nahoře, jeden sloupec ikonek vlevo, paleta buď nahoře nebo dole.
>
> Otázky: jaké funkce jsou v podobný aplikacích ty nejvíce používané? Co uživatelé nejvíce oceňují? Co nejvíce stahují/používají na jednoduché kresby a případně vzkyzy, screenshoty a nejvíce primitivní grafické práce? Na co si nejvíce stežují?
>
> #ExpertiKonzilium #5Why #MentalModels #ELI20 #FAQ
>
> Díky za tvůj důvtip
> Dodrž SW STANDARDS, zapiš zkušenosti a rozhodnutí do logů, podívej se co rezonovalo
> zapisuj důležité logu
>
> /sw-standardy

## Jak zadání čtu (výklad Kristíny, k potvrzení Ondřejem)

| Bod zadání | Výklad v 0.1 |
|---|---|
| „defaultně 256 barev“ | výběr „Další barvy“ ukáže mřížku 256 barev (16 × 16); pracovní paleta dole má 16 barev, levým tlačítkem barva 1, pravým barva 2 |
| „žádné další vrstvy“ | jeden obraz, žádné vrstvy; poslední nakreslený objekt (šipka, text, bublina…) jde ale upravit táhly, dokud nezačneš kreslit jinde, a dvojklikem jde znovu otevřít, pokud přes něj později nic nekreslíš |
| „rozlišení obrázku“ | rozměr v pixelech (Nový, Velikost obrázku, Velikost plátna) a DPI (Vlastnosti obrázku, zapíše se do PNG) |
| „znázorní místo ořezu“ | dialog Velikost plátna kreslí náhled s rámem nového plátna a šrafuje, co se odřízne; nástroj Ořez ztmaví okolí |
| „přepisy, primitivní retuž“ | zakrytí obdélníkem: barvou, okolní barvou (smaže text na jednobarevném podkladu, pak napíšeš nový), pixelací nebo rozmazáním |
| „sofistikované funkce více uložené“ | v nabídkách (ořez okrajů, otočení o úhel, DPI, větev historie, kvalita JPG), ne na lištách |
| „ve stylu řady Boy“ | barvy a čárové ikony jako PDF-boy (moderní vzhled), kompaktní text kvůli T460 |

## 2026-12-09 16:27 – druhé zadání (po vyzkoušení 0.1.0)

> Kristíno, je to pěkné. Přesně takhle jsem si to představoval - chválím undo/redo panel vpravo.
>
> Panel vlevo by unesl dokonce více ikon - přidej složitější tvary (prohnuté šipky, zvlněné, odšrtávací fajfky jako že "tohle je ok", červené X nebo !, případně "?" , jako toto je špatné, co je toto?, na toto upozorňuji...
>
> Panel vpravo může mít 2 sloupce ikon - pod některými můžeš nabízet celou množinu příbuzných funkcí (libovolné mnohoúhelníky, různějak zkosené), můžeš přidat i experimentální panel výrazného stylizovaného nadpisového písma... Čáry, křivky, vlnovky, u kterých můžu ladit šířku, barvu i míru skroucení.
>
> Mazání konkrétní barvy.
>
> Vložení speciálního symbolu (zejména pro oblast vědy, lékařství, fyziky a matematiky)
>
> Dolní panel barev mlže být větší: povoluji 48 barev - obsáhni všechny základní, plus pokryj základní odstíny, měj tam několik odstínů šedé...
>
> Rychlé volby:
> 1. Vyzkoušíš 0.1.0 na T460? --> (a) je to v pohodě, rychlé, stabilní
> 2. Další funkce --> (a) + (b) + (c) + (d)
> 3. Díra po přesunutém výběru --> (b)
> 4. Výchozí barva 1 --> (a)
> 5. Zvýrazňovač --> (a)
>
> Díky za tvou samostatnost

Volby z 0.1.0 znamenají: 2a přetažení obrázku z okna ven (Outlook, Teams), 2b tisk, 2c laso a křivka jako ve starém Malování, 2d obnova po pádu; 3b díra po přesunutém výběru se vyplní okolní barvou; 4a barva 1 zůstává červená; 5a zvýrazňovač si nechává šikmý plochý hrot.

### Jak druhé zadání čtu (výklad Kristíny pro 0.2)

| Bod | Výklad |
|---|---|
| „panel vlevo unese více ikon“ | levý sloupec nástrojů má 2 sloupce (jako sada nástrojů starého Malování); přibyly prohnutá a zvlněná šipka, křivka, vlnovka, laso a přímé značky ✓, ✗, !, ? |
| „panel vpravo 2 sloupce ikon, pod některými množina příbuzných“ | nad historií je galerie tvarů ve 2 sloupcích; každé tlačítko je rodina (šipky, čáry, mnohoúhelníky, hvězdy, značky, bubliny, nadpisy, rámečky) a rozbalí nabídku variant |
| „libovolné mnohoúhelníky, různě zkosené“ | pravidelný n-úhelník (3–12 stran), kosodélník, lichoběžník, kosočtverec, trojúhelníky; zkosení a počet stran jdou ladit táhlem i na liště |
| „experimentální panel nadpisového písma“ | rodina Nadpisy: text s výrazným stylem (plakát, neon, razítko, komiks, duha, 3D, páska); upravuje se jako text |
| „čáry, křivky, vlnovky s laděním šířky, barvy a skroucení“ | čára má tvar rovná / oblouk / vlnovka / klikatice; šířka a barva jako dosud, míra prohnutí a vlnění táhlem i posuvníkem |
| „mazání konkrétní barvy“ | guma v režimu „jen barva 1“ (maže jen pixely barvy 1 do tolerance) a kyblík v režimu „všude“ (nahradí barvu v celém obrázku) |
| „speciální symbol“ | výběr symbolů se záložkami: řecká písmena, matematika, fyzika a jednotky, chemie, lékařství, šipky, indexy, značky; naposledy použité nahoře |
| „48 barev“ | paleta dole má 3 řady po 16: odstíny šedé, základní barvy, světlé a tmavé odstíny |

## 2026-12-09 19:06 – třetí zadání (po 0.2.0)

> Super, Kristino.
>
> Tohle je docela hezky tool. Lehky...
>
> Vis, co bychom jeste mohli? Pridat vic klavesovych zkratek a schovat je za nejakou zalozku nahore, kde je uzivatel bude mit na rane:
>
> Udelej proto maly panel a dej tam i moznost si neco namapovat.
>
> Budeme premyslet tak, abychom v kazdem kroku usetrili nekolik sekund a kliknuti.
>
> Zacneme nazvem filu:
> Vytvor ve Stazene soubory defaultni slozku "PaintBoyPics" nebo "PaintBoyOut" nebo neco takoveho, co uzivatele uvedomi, ze se jedna o vystupy tohoto programu.
>
> Defaultni nazev, at neobsahuje diakritiku a mezery, ale udelej ho vic "ajtackej" a "vyvojarskej" - treba "PaintBoyPic-datum"...
>
> Predpriprav se na rychly orez, vyrez, autosave, pridani textu, sipky, orez a potom ctrl c/ ctrl v...
>
> Podbidni rychle cerveny ramecek, sipku a bublinu s textem nebo neco takoveho
>
> Ke tvym volbam: 1 (a) X = křížek, Z = zakrytí zůstává · 2 (a) nadpisy všech 8 · 3 (a) lupa a (b) Ctrl+D duplikovat · 4 (a) obnova po pádu se ptá oknem
>
> Diky

### Jak třetí zadání čtu (výklad Kristíny pro 0.3)

| Bod | Výklad |
|---|---|
| „víc zkratek za záložkou nahoře, malý panel, možnost namapovat“ | v nabídkách nahoře záložka **Zkratky** (i Ctrl+K a tlačítko na liště) otevře malý panel: všechny zkratky po skupinách s hledáním; klik na klávesu a stisk nové ji přemapuje, kolize se vyřeší přesunem |
| „v každém kroku ušetřit sekundy a kliknutí“ | Ctrl+S u nového obrázku uloží bez dialogu, nový obrázek se ukládá sám, ořez platí hned po puštění myši, **Hotovo** (Ctrl+Enter) zkopíruje celý obrázek a uloží ho, při spuštění se vloží obrázek ze schránky |
| „složka ve Stažených souborech“ | `Stažené soubory\PaintBoyOut` (skutečná složka Stažené soubory, i přesunutá); vznikne při prvním uložení |
| „název bez diakritiky a mezer, ajťácký“ | `PaintBoyPic-20261209-190612.png`; vzor jde změnit v panelu |
| „rychlý ořez, výřez, autosave, text, šipky, ořez, Ctrl+C/Ctrl+V“ | ořez hned, výřez obrazovky beze změny (Ctrl+Shift+A), automatické ukládání nových obrázků, Hotovo zkopíruje a uloží |
| „podbídni rychle červený rámeček, šipku a bublinu s textem“ | na liště skupina **Rychle**: červený rámeček, červená šipka, bublina a **popisek** (jedním tažením rámeček kolem místa a bublina vedle něj s kurzorem pro psaní) |
| volby 3a, 3b | **lupa** (zvětšený výřez v kruhu se spojnicí k místu) a **Ctrl+D** (duplikuje výběr, živý objekt nebo naposledy položený objekt) |


## 2026-12-10 01:06 – čtvrté zadání: kritika 0.3.0 (hlasová zpráva 22 min, přepis faster-whisper, výtah)

Doslova v textu zprávy: „Kristíno zasílám kritiku. Docela dobré – jen je to už trochu přeplácané – mělo to být primitivní...
Teď budeme spíše ubírat a schovávat. Díky“

Z hlasovky (výtah, pořadí jako v nahrávce; citace zkrácené):

| Téma | Co řekl | Jak to čtu (Kristína) |
|---|---|---|
| Ikona aplikace | „není hezká“ | nová ikona |
| Paleta | místo 48 „jenom 32, dvě řádky“; tlačítka 256 barev a Vlastní „nevýrazná škatulka“, dát grafickou značku (jako ikona palety v nabídce Barvy) | 32 barev ve 2 řadách, tlačítka s obrázkem |
| Panel vlevo | 2 sloupce? „jestli by tam nebyl lepší jenom jeden sloupeček“; „z toho už je moc“, v nabídce Nástroje může zůstat všechno | 1 sloupec s každodenními nástroji, zbytek v nabídce, galerii a klávesách |
| Ikony | kapátko nepozná na první pohled; guma a výplň malinko předělat; ikona textu větší než ikona nadpisu, „není to intuitivní“; v nabídkách některé ikony menší než písmo; „zaměř se na velikost ikonek a jejich množství“ | nové ikony, větší kresba |
| Nový soubor | „ani se mě to nezeptalo, jestli chci uložit ten předešlej – to by mělo“ | ptát se vždy; tiché ukládání v pozadí pryč |
| Číslo v kroužku | „hezká funkce“, ale čísluje dál (66, 67), chybí vynulování; velikost 64 je v pixelech a je malá proti písmu 64 – „ať má stejnou jednotku jako písmo“ | čísla od 1 u každého obrázku + tlačítko „od 1“; velikost v bodech jako písmo |
| Zahnutá šipka, vlnovka | „někam to schovej… zajímavé, ale málo běžné“ | jen galerie a nabídka |
| Mnohoúhelník | „klikám a nějak to zamrzlo“; „bude se používat málo“ | z panelu pryč; klávesy nástrojů fungují i během kreslení |
| Lupa | „tu ikonku, takovou tu lupu, tu dej úplně pryč, to se mi nelíbí“ | lupa pryč celá |
| Písma | ponechat běžná, Impact a Comic Sans nechat; „místo Segoe Print dej jiný písmo“ | Tahoma místo Segoe Print |
| Stín pod objektem | „taková hovadina… objekty co nejjednodušší“ | volba stínu pryč |
| Text | táhla a kuličky rámečku překrývají písmo, při psaní text nepřečte; písmo mu přijde rozmazané a nevýrazné | rámeček s odstupem, při psaní bez táhel; ostřejší vyhlazení |
| Nadpis | nejdřív „dej pryč“, pak „beru zpět, nadpis a písmo tam nech“; pořadí voleb u textu a nadpisu je jiné, „matoucí, buď konzistentní“; ikona symbolu malinko menší | stejné pořadí voleb |
| Horní a dolní index | „H₂O₂ – co má Word“ | tlačítka x² a x₂ |
| Hotovo | ukládá do Stažených, „chválím“; „měl by mi dát nějakou notifikaci, třeba uloženo“ | krátké oznámení na plátně |
| Lišta nahoře | Šipka, Bublina „není to duplicita?“ (jsou i vlevo); ořez nahoře neaktivní, vlevo funguje, „mělo by tam být jednou“ | z lišty pryč duplicity, zůstane Hotovo |
| Popisek | klik vedle vytvořil další a další popisek | klik vedle text jen položí |
| Panely vpravo | po vypnutí galerie a historie „zmizely a už se neobjevily“ | chyba – oprava |
| Zkratky | „dobrý“, Výchozí vše „dobře“ | beze změny |

## 2026-12-10 před 02:21 – volby k 0.4 (bez nového zadání)

Doslova: „Rychlé volby: Panel vlevo: (a) jeden sloupec, jak je teď (doporučuji), (b) zpátky dva.--> (a) / Popisek (rámeček
s bublinou): (a) nechat jen v galerii a na Shift+B (doporučuji), (b) úplně pryč. --> (a) / Vložení obrázku ze schránky při
startu a ořez hned po puštění myši: (a) nechat (doporučuji), (b) vypnout. --> (a) / Další krok: (a) ostřejší písmo, porovnám
dvě vyhlazení na snímcích z Windows (doporučuji), (b) klávesa, která udělá výřez obrazovky rovnou do Paint-Boye, (c) zatím
nic, nejdřív zkouším. --> (a) + (b)“

Výklad: 1a, 2a, 3a beze změny; 4a + 4b = verze 0.5.0 (ostřejší písmo, výřez obrazovky odkudkoli na Ctrl+PrtSc).

## 2026-12-10 20:03 – páté zadání (po 0.5.0, se snímkem okna)

Doslova: „Kristíno, docela dobré - teď by to chtělo otestovat na provozu. Za mě teď docela dobré - je postrádám zaoblenou
šipku, jakou jsi měla někde dřív. Speciálně šipky budou často používané - chtělo by to , aby byly na ráně a umožnily rovné,
i zakřivené tvary. Co se nejvíce bude používat? Výřez, vložení, šipka, číslo v kruhu, zvýrazňovač, červený rámeček, červený
text.... Takové věci by měly být na ráně... Napadá tě ještě něco? Zase nechci jít proti konvencím... Vezmi tohle v úvahu.
Pak prosím přesuň info o obrázku dolu, jak ukazuje šipka. Teď je tam instrukce o používání barev, ale tohle asi každý zná,
dej tam místo toho rozlišení orázku, pixely, DPI., barvy, jmeno, cestu k uložení...“

Rychlé volby: 1a (spouštění s Windows jako volba, výchozí vypnutá); 2a (počká na zkoušku 0.5 na T460) + 2b „256 dní,
nebo 256 souborů“; 2c ne („každý si udělá Ctrl A/V Ctrl C“); 3 (červený text s obrysem barvou 2?) „nevím“.

### Jak páté zadání čtu (výklad Kristíny pro 0.6)

| Co | Výklad |
|---|---|
| Zaoblená šipka | byla to „Prohnutá šipka“ (v 0.4 z panelu pryč). Konvence Excalidraw/Snagit: jedna šipka, prostřední táhlo ji prohne |
| Na ráně | nahoru v panelu šipka, číslo, zvýrazňovač, obdélník, text (Oblíbené jako ve Snagitu); červená je výchozí barva 1, nic nového na lištu |
| Info dole | místo nápovědy k barvám dva řádky: px, DPI, cm, počet barev / jméno, velikost, složka (jako stavový řádek IrfanView) |
| Úklid | do Koše, co je nad 256 nejnovějších nebo starší než 256 dní; jen soubory podle šablony jména |

## 2026-12-10 21:22 – šesté zadání (volby k 0.6 a ikona)

Volby: 1a (každý nástroj si pamatuje svou barvu), 2a (Výřez a Vložit s textem; doporučovala jsem b), 3a (pravé tlačítko
na objektu: Kopie, Smazat, Do popředí; doporučovala jsem b).

Doslova: „Hele a udělej tomu hezčí ikonku - primitivní neznamená ošklivý. Ale praktický a harmonický... Udělej ikonku,
který reprezentuje malování, kreslení a praktičnost, rychlost a eleganci“

Výklad: ikona vybraná z 6 náčrtů (dlaždice, tužka, tah, šipka, zvýrazňovač v různých kombinacích): tužka = kreslení,
švih tahu = rychlost, šipka = popisky ve snímku, tmavomodrá dlaždice a dvě teplé barvy = klid a elegance; v 16 px zůstane
oranžová šipka a žlutý roh tužky. „Do popředí“ v obrázku bez vrstev = nakreslit objekt znovu navrch.

## 2026-12-10 22:36 – sedmé zadání (ikona znovu, průvodce)

Doslova k ikoně: „Tušku dej šikmo svisle, jako když na něco píše - tohle vypadá jako by z tužky soptila šipka. Motivy
i barvy jinak dobré - zkus si pohrát s uspořádáním. Něco mi tam ale chybí - zkus tam přidat písmeno A nebo jiné písmeno
a šipkou ukázat, že to A míří jinam - nebo něco takového. aby to mělo ale smysl“

Doslova k průvodci: „Hele, můžeš udělat v Nápovědě udělat "Tutorial" jako máme ve Sluneční Soustavě 200? 2 minuty -
a titulky s ikonkami a piktogramy - co se děje, co kam přesouváš ---> Na začátku měj vygenerované 4 obrázky typické
UseCasy ukaž změny, šipky text a co bude nad rámec editoru, to okomentuj ("tak, a tohle pošlu Dr. Novákovi do mailu -
ať změní ve to a to ve své appce; sem kliknout; tohle smazat; tohle přesunout sem; zde opravit chybu... Uděláš to?“

Další krok: (a) počká na zkoušku 0.5–0.7 v provozu.

### Jak sedmé zadání čtu (výklad Kristíny pro 0.8)

| Co | Výklad |
|---|---|
| Ikona | bílá karta = snímek, A + šipka do čárkovaného místa = „A patří sem“ (typická poznámka ve snímku), tužka šikmo jako při psaní; vybráno ze 4 uspořádání |
| Průvodce | jako `tutorial.js` v S200: ukazatel kliká na skutečná tlačítka (bliknou), dole psaný popis s piktogramy, štítek klávesy, čas a postup; 2 min |
| 4 případy | formulář → Dr. Novák (mail), dialog tisku → kolegyně (chat), webová stránka → správce (požadavek), tabulka → ekonomka (mail, zakrytí r. č.) |
| Bezpečnost | samostatné okno, dočasná kopie nastavení, nic se neukládá, schránka se nemění; všechny obrazovky a jména vymyšlené (repo je veřejné) |


## 2026-12-11 02:45 – osmé zadání (volby k 0.8, celková kontrola)

Doslova: „1a / 2b / Proved celkovou kontrolu a podrobne testovani - vse proved a otestuj / Proved alignment a logovani
zkusenosti podle. /sw-standardy / Proved: /session-handoff“ (v 08:30: „Ahoj, prosim pokracuj. Dokonci sve sdeleni.“)

Volby: 1a = ikona 0.8 zůstává; 2b = průvodce dostane pátý případ (nabídnutý jako „návod se zvýrazněním oblasti“).

### Jak osmé zadání čtu (výklad Kristíny pro 0.9)

| Co | Výklad |
|---|---|
| Pátý případ | nastavení plné voleb → Zvýraznění oblasti → čísla kroků → stránka příručky; pět případů = 2,5 minuty a aplikace to říká (nezkracovala jsem čtení popisů, aby se vešlo do dvou) |
| Celková kontrola | projít rizikové cesty (zavírání a otázky, ukládání, úklid, průvodce, běh na pozadí) a doplnit zkoušky tam, kde žádné nebyly: modální okna, myš přes plátno, každý nástroj a varianta galerie, každý příkaz, náhodná práce, dlouhý běh, 125 %, poškozené soubory |
| Nálezy | každá chyba dostala test, který ji hlídá; změnu chování (otázka i na neupravený výřez) dávám Ondřejovi k potvrzení |
| Standardy | `std check` (S1 splněna, na S2 by prošel taky), deník při události, lekce, podněty, deník do STANDARDS |

## 2026-12-18 00:03 – deváté zadání (volby k 0.9)

> Ahoj, prosim navaz v tomto projektu a jed dal.. Predavam info u minule sesny. Podivej se na startovni prompt a na ukoly. Navaz a pokracuj dal ve vyvoji. Dik
> Volby jsou 1a 2a 3a 4a

| Co | Výklad |
|---|---|
| 1a | výřez obrazovky zůstává neuložený hned po vzniku (zavření i další výřez se zeptají) |
| 2a | průvodce zůstává 2,5 minuty |
| 3a | etapa standardů S2 |
| 4a | v TODO ani v předávce čtvrtá volba nebyla; beru jako „pokračuj“ a ptám se, co tím myslel |
| Jeď dál | bez nových funkcí na očích (směr „primitivní“): doplnit chybějící kontroly průvodce z TODO, pak čekat na zkoušku v provozu |

## 2026-12-24 22:32 – desáté zadání (celá řada Boy, přes noc do 5:00)

Doslova (části, které se týkají Paint-Boye; zbytek je o PDF, OCR a testovacích skenech v jiných repech):

> Je ti asi jasné, že "Boy" je jedna řada... Je to jako Microsoft Office Word, Excel, Powepoint, Outlook, tak podobně je to se softwarem "Boy" jedná se o sourozenecké programy na čtení PDF, základní editace PDF, pokročilá editace PDF, listování obrázky, a rychlé kreslení....

> Dal, rozhoduj ve vsem za me. Pujdu ted spat, ale do peti do rana chci mit sakum prdum vymazlenou rodinu software, rozumis? Chci, aby to bylo podobne urovni, jako placeny Adobe Acrobat...
> Chci otestovane funkce […]
> Chci maximalni uzivatelskou kontrolu... A pokud uzivatel bude mit iniciativu, chci aby se doklikal k pozadovanym funkcim sam a ty funkce tam byly a on je nasel... Soucasne nechci, aby ho UI prehltilo ikonami hned na uvitanou...
> Nabehnuti vseho chci do 1 sekundy... Nejake funkcionality se mohou nahravat pozdeji, kdyz to uzivatele nazatizi - ty najdi, ktere momenty to jsou a udelej to tak...
> Nahravani musi byt rychle. Ukladani take. A jasne... Nesmi si nic omylem prepsat nebo smazat.
> […] podivej se do ruznych troubleshootingu a for na redditu a vsude mozne - co lide nejvic poptavaji […] a co je nejvic sere a presne takove funkce tu vyres take...

### Jak desáté zadání čtu (výklad Kristíny pro 1.0)

| Co | Výklad |
|---|---|
| Přednost má dřívější „primitivní“ | na lištu ani do panelu nic nepřibylo; všechno nové je v nabídkách, na klávesách a v hledání (Ctrl+F) |
| „Nic omylem přepsat nebo smazat“ | Ctrl+S u otevřeného souboru zakládá novou verzi (pravidlo PicsVieweru `_v02.0`), přepsání je vlastní příkaz a starý obsah jde do Koše, zahozený obrázek jde den vrátit |
| „Aby se doklikal a našel“ | hledání příkazů i lidovými slovy, okno Všechna nastavení (dřív část hodnot jen v ini), víc položek v nabídkách |
| „Rodina“ | společná smlouva `nastroj.json` (repo PDF-boy, `docs/SADA_BOY.md`), Otevřít v…, Odeslat do |
| „Do 1 sekundy“ | měří CI při každém sestavení; hledání sourozenců, čtečka JSON a seznam příkazů se načítají až při prvním použití |
| „Co lidi štve“ | rešerše v docs/RESERSE.md, oddíl 6 |


# Změny

## 1.3.0 – 2026-12-25

- **Ostré okno i na druhém monitoru.** Když měl monitor jiné měřítko než hlavní (notebook 125 % a vedle monitor 100 %, dok, změna
  v Nastavení Windows), Windows okno Paint-Boye jen roztáhly jako obrázek: rozmazané písmo i to, co se kreslí. Teď se okno po přesunu
  samo přestaví ve správné velikosti. Obrázek, historie, nástroj i rozepsaný text zůstanou a při 100 % je bod obrázku vždy jeden bod monitoru.
- **Ctrl+PrtSc jde i nad otevřeným dialogem.** Výřez dostane vlastní okno Paint-Boye, dialog i rozdělaný obrázek zůstanou, jak byly.
  Dřív se přes dialog otevřela otázka, jestli rozdělaný obrázek nahradit.
- **Dlouhý obrázek se tiskne na víc stran.** Výřez dlouhé stránky se dřív zmenšil na jediný list do nečitelného proužku. Teď se rozdělí
  a řízne v mezeře mezi řádky, v dialogu tisku jde vybrat jen některé strany a náhled je ukáže vedle sebe. Okraje jsou užší (1,27 cm)
  a obrázek je na papíře přesně tam, kde ho ukázal náhled.
- **Všechna nastavení: ano a ne se zaškrtává.** Dřív tam bylo textové pole s anglickým „True“ a zapnuté výchozí se tvářilo jako změněné.
- Hlášení při otevření souboru (třeba že ze skenu s víc stranami je otevřená jen první) už nepřepíše nápověda nástroje.
- Seznamy na lištách (tloušťka, písmo, zoom) mají stejné písmo jako popisky vedle nich a i nejdelší položka se vejde celá.

## 1.2.0 – 2026-12-25

- **Psaní textu jako jinde ve Windows.** Text (i v bublině, popisku a nadpisu) jde označit tažením myší, dvojklikem slovo, Shift+šipkami
  nebo Ctrl+A. Ctrl+C, Ctrl+X a Ctrl+V pracují s označeným textem, psaní ho nahradí. Ctrl+šipky skáčou a Ctrl+Backspace a Ctrl+Delete
  mažou po slovech, Ctrl+B je tučně, Ctrl+I kurzíva. Totéž nabídne pravé tlačítko nad textem. Dřív to při psaní nešlo vůbec.
- **Ctrl+Z při psaní vrací po slovech.** Dřív jeden stisk smazal celý rozepsaný text. Když už není co vrátit, prázdný text se jen zavře.
- **Ctrl+C při psaní bez označení** text položí a zkopíruje celý obrázek. Dřív se nestalo nic a do mailu se vložil starý obsah schránky.
- **Hotovo už neřekne „Zkopírováno“, když se to nepovedlo.** Schránku občas drží jiný program (vzdálená plocha, správce hesel). Paint-Boy
  teď napíše NEZKOPÍROVÁNO, obrázek přesto uloží a okno neschová. Vyjmout v takové chvíli nic nesmaže a výřez obrazovky se neztratí.
- **Co se nepovede v pozadí, řekne stavový řádek** (jednou, žádné okno): průběžná záloha nemá kam zapsat (a zkouší to dál), nastavení
  nejde uložit, složka nejde otevřít, údaje fotky se do BMP a GIF nevejdou, některý z víc otevíraných souborů se neotevřel.

## 1.1.2 – 2026-12-25

- **Na síťovém disku a flashce se starý obsah neztratí.** Koš tam není a „dát do Koše“ by tam znamenalo smazat natrvalo. Paint-Boy to
  teď pozná předem: při Uložit přes původní nechá starý obsah vedle jako `jméno_puvodni-datum` a řekne to už v otázce, a denní úklid
  složky s výstupy na takovém disku nic nesmaže. Na běžném disku počítače se nic nemění.

## 1.1.1 – 2026-12-25

- **Nápověda (F1) je čitelná a jde v ní hledat.** Dřív byly dlouhé řádky uříznuté u pravého okraje a muselo se posouvat do stran.
  Text se teď zalamuje na šířku okna, klávesy mají vlastní sloupec, nadpisy jsou vidět a pole nahoře nechá jen řádky k tomu,
  co hledáš (i lidovými slovy). Esc smaže hledání a pak okno zavře; dřív Esc nedělal nic.
- **Ostrý výřez i na monitoru s jiným měřítkem** (třeba notebook 125 % a vedle monitor 100 %, nebo po připojení k doku). Windows by
  programu takový monitor přepočítaly, takže by snímek byl rozmazaný, jinak velký a zvýrazněné okno by nesedělo. Výřez teď počítá
  ve skutečných bodech každého monitoru; platí i pro stejné místo znovu, dlouhou stránku a celou obrazovku.
- **Snímek celé obrazovky se otevře tak, že je vidět celý.** Dřív měl vždycky zbytečný svislý posuvník a uříznutá spodní táhla.
- **Nabídka Nástroje je kratší:** na T460 byla vyšší než místo pod lištou. Méně používané nástroje jsou v podnabídkách
  Další šipky a čáry, Další tvary a Další značky; klávesy, panel, galerie i hledání příkazů zůstaly.
- Otočit o úhel: rychlá tlačítka jsou v jedné řadě.

## 1.1.0 – 2026-12-25

Druhá část nočního zadání: co lidem na nástrojích na snímky chybí (docs/RESERSE.md, oddíl 6). Lišta se nemění, všechno je v nabídkách.

- **Výřez dlouhé stránky (Soubor → Další výřezy):** táhneš přes obsah stránky, Paint-Boy ji sám posouvá dolů a složí do jednoho
  obrázku. Lišta stránky, patička, posuvník ani bublina chatu se v něm neopakují. Zastaví ho konec stránky, Esc nebo pohyb myší
  a co je hotové, zůstane. Když se stránka neposune nebo snímky nenavazují, řekne to. Nejvýš 20 000 px (Všechna nastavení).
- **Výřez okna jedním klikem:** ve výřezu se okno pod myší zvýrazní a klik ho vezme přesně po okraj. Tažení bere oblast
  jako dřív, M celý monitor, Enter všechny monitory, Esc ruší.
- **Stejné místo znovu (Shift+PrtSc, odkudkoli):** zopakuje poslední výřez bez vybírání. Hodí se, když se obsah mění
  a snímky mají být stejně velké.
- **Výřez se zpožděním:** odpočítá 3 sekundy (1–60 ve Všech nastaveních), takže stihneš otevřít nabídku nebo bublinu,
  která jinak zmizí. Klik na odpočet ho zruší.
- **Rámeček kolem obrázku (nabídka Obrázek):** tenká linka nebo bílý okraj, aby snímek na bílé stránce nesplýval. Obrázek
  o rámeček povyroste, nic se nezakryje; tloušťka a barva se pamatují.
- Zvláštní výřezy (dlouhá stránka, stejné místo, se zpožděním, celá obrazovka, odkudkoli) jsou v nabídce Soubor pohromadě
  pod **Další výřezy**; hledání příkazů je najde i pod slovy „rolování“, „časovač“ nebo „znovu“.
- Vysoký úzký obrázek se otevře na šířku okna od začátku, ne jako nečitelný proužek; celý ho ukáže Zobrazení → Na velikost okna.
- Když je otevřených víc oken a první se zavře, klávesy pro výřez převezme další (dřív přestaly platit).

## 1.0.0 – 2026-12-25

Desáté zadání („rodina software … podobné úrovni jako placený Adobe Acrobat“, „nesmí si nic omylem přepsat nebo smazat“,
„aby se doklikal k požadovaným funkcím sám“, docs/ZADANI.md). Lišta ani panel nástrojů nemají o ikonu víc.

- **Otevřený soubor se nikdy nepřepíše sám.** Ctrl+S uloží vedle něj novou verzi (`foto.png` → `foto_v02.0.png`, stejné
  pravidlo jako PicsViewer), další Ctrl+S už jen aktualizuje tuhle verzi. Přepsat původní soubor jde vlastním příkazem Soubor → Uložit
  přes původní…; jeho starý obsah jde do Koše (kde Koš není, zůstane vedle). Kdo chce postaru, vypne to v Nastavení.
- **Vrátit zahozený obrázek:** odpověď Ne při zavírání už není konec – obrázek se 24 hodin drží (nejvýš 5) a Soubor →
  Vrátit zahozený obrázek ho vrátí.
- **Kde dřív šlo přijít o data** (prověrka řady Boy, všech 8 bodů): vícestránkový TIFF a animovaný GIF se nepřepíšou jednou
  stranou; soubor, který mezitím změnil jiný program, se nepřepíše potichu; Uložit jako se zeptá i u jména s tečkami
  („foto 24.12.2026“); při plném disku, odpojené síti nebo zamčeném souboru zůstane původní soubor celý; záloha po pádu
  i nastavení se zapisují tak, že starší verze platí, dokud není nová hotová; u 16bitových PNG a TIFF to Paint-Boy řekne.
- **Údaje fotky** (datum pořízení, přístroj, místo) uložení přežijí ve formátech JPG, PNG a TIFF; vypnout jdou v Nastavení.
  Náhled uvnitř fotky se nepřenáší schválně: ukazoval by místa, která jsi začernil.
- **Hledání příkazů (Ctrl+F, Nápověda → Najít příkaz):** píšeš, co chceš udělat („rozmazat“, „zmenšit“, „kybl“), Enter to
  udělá. Najde všechny příkazy, nástroje i tvary z galerie a ukáže, kde v nabídce jsou a jakou mají klávesu.
- **Nastavení (Ctrl+,) a Všechna nastavení:** každá hodnota, kterou Paint-Boy má, jde najít a změnit v okně, s vysvětlením
  a návratem na výchozí. Dřív část z nich byla jen v souboru `PaintBoy.ini`.
- **Řada Boy:** Soubor → Otevřít v… předá obrázek PicsVieweru, OCR-boyi nebo PDF-boyi, když leží ve složce vedle
  (neuložené úpravy se nejdřív uloží). Paint-Boy má svůj popis `nastroj.json`, takže ho ostatní programy řady najdou taky.
  Volba v Nastavení přidá Paint-Boy do nabídky Průzkumníka Odeslat do.
- **Víc obrázků najednou:** v dialogu Otevřít, přetažením i přes Odeslat do; každý dostane vlastní okno (nejvýš 10).
  Nové okno Ctrl+Shift+N. Víc oken si navzájem nepřepíše nastavení ani vlastní klávesy.
- **Rychlejší velké snímky:** překreslení 4K snímku při zmenšení 55 → 3,5 ms, Full HD při 74 % 21 → 3,4 ms (Windows CI).
- **Symboly jedné velikosti:** ⊕ ⊖ ⊙ ∅ ✓ a další, které zvolené písmo nemá, se kreslí jedním písmem, stejně velké jako
  text a na stejné lince (dřív je Windows braly z pěti různých písem).

## 0.9.1 – 2026-12-18

Volby k 0.9: 1a, 2a, 3a. Aplikace se pro uživatele nemění.

- Výřez obrazovky zůstává neuložený hned po vzniku (1a) a průvodce trvá 2,5 minuty (2a) – obojí potvrzené beze změny.
- Etapa standardů zvednutá na S2 (3a): `std check --ratchet` průměr 1,00, nová základna.
- Dvě opravy průvodce z 0.9 mají konečně vlastní kontrolu: (a) myš do nabídek a plátna spolkne, rámeček okna ne,
  sedm běžných kláves (P, Del, Ctrl+Z, Ctrl+O, Ctrl+N, Ctrl+S, F1) nic nezmění a neotevře dialog; po průvodci myš
  zase chodí; (b) křížek a zvýraznění oblasti vybere ze skutečné nabídky Nástroje a položku ukáže označenou
  (`Tutorial.MenuPicks`). Obě kontroly bez opravy padají (ověřeno mutací). Zkouška v Linuxu 180/180, ve Windows 187/187 (CI 50229951215, start 401–420 ms, zip 284 kB).

## 0.9.0 – 2026-12-11

Volby k 0.8: 1a (ikona zůstává), 2b (pátý případ průvodce) a pokyn „proveď celkovou kontrolu a podrobné testování“
(osmé zadání, docs/ZADANI.md).

- **Průvodce má pátý případ:** obrazovka nastavení plná voleb → Zvýraznění oblasti (okolí ztmavne) → čísla kroků →
  stránka příručky oddělení. Pět případů trvá 2,5 minuty a nabídka, titulek i hodiny to říkají. Nástroje, které nejsou
  v panelu (křížek, zvýraznění oblasti), ukazatel najde ve skutečné nabídce Nástroje. Dokud průvodce hraje, klikání
  a klávesy kromě mezerníku, → a Esc v jeho okně nic nedělají.
- **Výřez obrazovky je neuložený hned:** když ho neupravíš a zavřeš okno nebo uděláš další výřez, Paint-Boy se zeptá
  (dřív ho zahodil bez otázky). Obrázek vložený ze schránky se bez úprav dál neptá – ve schránce zůstává. Otázka
  u nového obrázku říká, kam ho „Ano“ uloží.
- **Hotovo při nedostupné složce výstupů** (odpojený disk) už netvrdí, že je vše v pořádku: řekne „Zkopírováno do
  schránky, ale ULOŽIT SE NEPOVEDLO“ a obrázek zůstane neuložený.
- **Úklid výstupů je přísnější:** do Koše jdou jen soubory, jejichž jméno má přesně tvar šablony (text doslova, datum
  jako číslice, případně pořadové -2). Cizí obrázek ve složce PaintBoyOut, i kdyby začínal stejně, zůstane.
- **Zvýraznění oblasti** je v nabídce Nástroje u rámečků (dřív poslední položka, na nízké obrazovce pod okrajem).
- **Opravy z kontroly:**
  - guma při šikmém tahu mazala kousek mimo oblast kroku – po Zpět zůstávaly smazané tečky;
  - myšlenková bublina nechávala po Zpět zbytky kroužků;
  - při 100 % se po zoomu kolem kurzoru mohlo kreslit o pixel vedle toho, co je pod kurzorem;
  - nepovedené uložení nechávalo ve složce dočasný soubor;
  - v průvodci ukazatel u křížku „klikal“ do rohu panelu nástrojů;
  - průvodce trval ve skutečnosti déle, než sliboval (kroky animací se protahovaly); teď drží čas scénáře;
  - nabídka na pravé tlačítko nad výběrem po sobě nechávala položky v paměti (při běhu na pozadí celé dny by přibývaly);
  - klik na úplný pravý okraj mřížky 256 barev vybral první barvu další řady;
  - hodnota „NaN“ v `PaintBoy.ini` dala nesmyslné číslo; jméno výstupu shodné se jménem zařízení Windows (CON, NUL…)
    dostane předponu; když se ukládání nastavení přeruší v půlce, příští start si vezme rozepsanou kopii.
- **Zkoušky (jen pro vývoj):** otázky na uložení (Ano / Ne / Zrušit, selhané uložení, formát, který nejde uložit),
  všechny dialogy se snímky, výběr výřezu myší, myš přes plátno při různém zoomu, všech 32 nástrojů a 136 variant
  (celá galerie, nejsilnější čáry, směry tahu, režimy) s porovnáním pixelů po Zpět, každý příkaz v pěti stavech, 400 náhodných akcí, průvodce jako samostatný
  proces, 30 kol práce s měřením paměti a objektů Windows, obrázek 3840 × 2160, rozložení okna při 125 %.
  K tomu obě okna barev (mřížka 256 barev, Vlastní barva). Ve Windows 184 kontrol ve skutečném okně a 41 testů jádra.

## 0.8.0 – 2026-12-10

Sedmé zadání (docs/ZADANI.md): ikona s písmenem a tužkou šikmo svisle, průvodce jako ve Sluneční soustavě 200.

- **Průvodce (Nápověda → Průvodce, Shift+F1), 2 minuty:** čtyři typické případy na vymyšlených obrazovkách – chyba
  ve formuláři pro Dr. Nováka, návod pro kolegyni (kam kliknout), úprava stránky (přesunout, smazat), tabulka s chybou
  a rodným číslem (zakrytí). Ukazatel „kliká“ na skutečná tlačítka, dole se píše popis s piktogramy nástrojů a štítky kláves,
  běží čas a postup. Ke každému případu i co bude dál mimo editor: mail Dr. Novákovi, chat s kolegyní, požadavek pro
  správce webu, mail ekonomce. Mezerník = pauza, → = další případ, Esc = konec. Běží v samostatném okně s dočasnou kopií
  nastavení: tvůj obrázek, nastavení, schránka i složka výstupů zůstanou netknuté.
- **Nová ikona:** bílá karta (snímek) s písmenem A, oranžovo-červená šipka ukazuje „A patří sem“ do čárkovaného místa
  a tužka stojí šikmo jako při psaní.
- **Oprava:** v nízkém okně přešel panel nástrojů na 2 sloupce, ale nerozšířil se – půlka nástrojů nebyla vidět
  (mohlo se stát na T460 při 125 %).

## 0.7.0 – 2026-12-10

Volby k 0.6: 1a (barva pro každý nástroj), 2a (Výřez a Vložit s textem), 3a (nabídka na pravé tlačítko) a nová ikona.

- **Barva pro každý nástroj** (jako Greenshot a Snagit): šipka, rámeček, text, číslo… si pamatují svou barvu 1; nová je
  výchozí červená. Výběr, ořez, kapátko a guma vlastní barvu nemají: barva zvolená v nich (třeba kapátkem) přejde na
  nástroj, který přijde potom. Zvýrazňovač má svou žlutou jako dřív. Vypnout jde v `PaintBoy.ini` (`color.pertool`).
- **Lišta:** Výřez a Vložit mají vedle ikony i text, jako Hotovo.
- **Pravé tlačítko na objektu** (u výběru a nástrojů objektů): Upravit, Kopie vedle (Ctrl+D), Do popředí, Smazat (Del).
  Do popředí nakreslí objekt znovu navrch (objekty jsou v obrázku jako pixely); smazat a upravit jde to, přes co se
  pak nekreslilo (jinak Ctrl+Z). U tužky, gumy, výplně a kapátka zůstává pravé tlačítko barvou 2 jako v Malování.
- **Nová ikona aplikace:** tmavomodrá dlaždice, tužka a za ní rychlý oranžovo-červený tah, který končí šipkou.

## 0.6.0 – 2026-12-10

Páté zadání (docs/ZADANI.md): zaoblená šipka na ráně, nejpoužívanější věci na ráně, údaje o obrázku dole; volby 1a, 2a + 2b.

- **Šipka rovná i zakřivená jedním nástrojem:** obyčejná šipka (a čára) má prostřední táhlo; tažením se prohne do oblouku,
  zpátky na přímku je zase rovná (jako v Excalidraw a Snagitu). Prohnutá šipka se znovu otevře v nástroji Šipka.
- **Nejpoužívanější nahoře v panelu:** pod výběrem a ořezem Šipka, Číslo v kruhu, Zvýrazňovač, Obdélník (rámeček), Text;
  barva 1 je výchozí červená, zvýrazňovač má svou žlutou. Výřez a vložení jsou na liště a na klávesách.
- **Údaje o obrázku dole u palety** místo nápovědy k barvám: rozměr v px, DPI, velikost při tisku, počet barev
  (průhlednost), jméno, velikost souboru a složka. Klik na 1. řádek = Vlastnosti obrázku, na 2. = otevře složku.
  Stavový řádek už rozměr a jméno neopakuje („✓ Uloženo“ do další změny).
- **Spouštění s Windows (volba, výchozí vypnutá):** Zkratky → Výstup. Paint-Boy se spustí schovaný, bez okna a bez ikony
  u hodin, takže Ctrl+PrtSc jde hned po zapnutí počítače. Zavření okna ho po otázce na uložení jen schová,
  úplně ho ukončí Soubor → Konec. Další spuštění Paint-Boye jen ukáže okno toho na pozadí.
- **Úklid složky PaintBoyOut:** jednou denně pár sekund po startu jdou obrázky nad 256 nejnovějších nebo starší než
  256 dní do Koše (ne natrvalo). Bere jen soubory pojmenované podle šablony; otevřený obrázek ani cizí soubory nikdy.
  Vypnout jde v Zkratky → Výstup.

## 0.5.0 – 2026-12-10

Volby k 0.4: 1a (panel v jednom sloupci), 2a (popisek jen v galerii a na Shift+B), 3a (vložení při startu a ořez hned
zůstávají), 4a + 4b.

- **Ostřejší písmo:** text, bubliny a popisky se kreslí bez posunu o půl pixelu a s lineárním mícháním; tahy písmen jsou
  tmavé a ostré (dřív šedé a světlé). Vybráno ze 7 nastavení na snímku z Windows (text-ostrost.png); ClearType ne,
  nechal by v uloženém obrázku barevné lemy.
- **Výřez obrazovky odkudkoli:** Ctrl+PrtSc i z jiného okna vyfotí obrazovku, jak je, nechá vybrat oblast a otevře ji
  v Paint-Boyi (i schovaném na liště). Paint-Boy musí běžet. Klávesa jde změnit v panelu Zkratky; když ji má jiný
  program, Paint-Boy to napíše. Rozdělaný obrázek se nejdřív zeptá na uložení; Zrušit nechá výřez ve schránce.

## 0.4.0 – 2026-12-10

Podle kritiky 0.3.0 (hlasová zpráva, docs/ZADANI.md: „přeplácané, mělo to být primitivní – ubírat a schovávat“).

- **Méně na očích:** panel vlevo v jednom sloupci se 17 každodenními nástroji (zbytek v nabídce Nástroje, v galerii
  a na klávesách); lišta nahoře bez dvojic s panelem (pryč Rámeček, Šipka, Bublina, Popisek, ořez, otočení, velikost,
  vyjmout), zůstalo Hotovo; paleta 32 barev ve 2 řadách; volba stínu pod objektem pryč; lupa pryč celá.
- **Ukládání:** nic se neukládá samo v pozadí; při zavření a novém obrázku se Paint-Boy vždy zeptá. Hotovo a Ctrl+S
  uloží nový obrázek do PaintBoyOut bez dialogu a ukážou na plátně krátké „✓ Uloženo“.
- **Opravy:** galerie a historie vpravo šly po vypnutí obou znovu zapnout jen naslepo (zůstaly skryté); klik vedle
  popisku či textu vytvářel další a další (teď ho jen položí); uprostřed mnohoúhelníku nešel zvolit jiný nástroj
  klávesou („zamrzlo“); Oříznout na liště bylo neaktivní (teď jeden ořez, v nabídce funguje i bez výběru).
- **Číslo kroku:** u každého obrázku čísluje od 1, „↺ Od 1“ v liště; velikost v bodech jako písmo (kroužek = 2 × body).
- **Text:** rámeček a táhla s odstupem od písmen; horní a dolní index (x², x₂); stejné pořadí voleb u textu, nadpisu
  a bubliny (písmo → styl → index → symbol); písmo Tahoma místo Segoe Print.
- **Ikony:** nová ikona aplikace; kapátko, guma, výplň, nadpis, 1:1 a popisek nakreslené znovu; ikony v nabídkách větší;
  tlačítka 256 barev a Vlastní s obrázkem.

## 0.3.0 – 2026-12-09

Podle třetího zadání (docs/ZADANI.md): víc kláves schovaných za záložkou nahoře s možností přemapování, výstupy do vlastní
složky, rychlá cesta snímek → popisek → Ctrl+C/V. Volby k 0.2: 1a, 2a, 3ab (lupa a Ctrl+D), 4a.

- **Panel Zkratky** (záložka v nabídce, Ctrl+K, ⌨ na liště): všechny příkazy a nástroje po skupinách, hledání, klávesa se
  změní kliknutím a stiskem nové, + další klávesa, Del smaže, ↺ a Výchozí vše; střety vyřeší sám, AltGr a vyhrazené klávesy
  odmítne. Vlastní klávesy v `keys.map`, hned v nabídkách, bublinách i F1. Druhá záložka **Výstup a rychlost**.
- **Výstupy do Stažené soubory\PaintBoyOut** jako **PaintBoyPic-RRRRMMDD-HHMMSS.png** (šablona jména jde změnit).
  Upravený nový obrázek se ukládá sám v pozadí; Ctrl+S u nového obrázku bez dialogu; Uložit jako začíná ve složce výstupů.
  Otevřený soubor se sám nikdy nepřepisuje. Nový obrázek se při zavření neptá (je uložený). Ctrl+Shift+E otevře složku.
- **Hotovo** (Ctrl+Enter, tlačítko na liště): položí rozdělaný objekt, zkopíruje celý obrázek a nový obrázek uloží.
- **Lišta Rychle:** červený Rámeček, Šipka, Bublina a **Popisek** (nový nástroj Shift+B: rámeček kolem místa a bublina
  s textem vedle, ocas míří k rámečku, po tažení se rovnou píše).
- **Lupa** (Shift+O, galerie Rámečky): zvětšený výřez v kroužku se spojnicí; 150–600 %, ostré pixely u celých násobků.
- **Ctrl+D:** kopie výběru, živého objektu nebo naposledy položeného objektu o 12 px vedle.
- **Ořez hned po puštění myši** a návrat k předchozímu nástroji (Ctrl+Z vrátí; volba v panelu).
- **Při startu se vloží obrázek ze schránky** (ne vlastní výsledek z minula; volba v panelu).
- Klávesy navíc: Alt+1…9 rychlé barvy, Tab předchozí nástroj; `[` a `]` (na české klávesnici `ú` a `)`) jdou přemapovat.
- Galerie bez písmen kláves v názvech (po přemapování by lhala).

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

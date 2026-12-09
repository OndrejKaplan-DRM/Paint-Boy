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

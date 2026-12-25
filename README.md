# Paint-Boy

Rychlé a jednoduché kreslení ve stylu starého Malování, upravené pro **snímky obrazovky**: šipky rovné, prohnuté i zvlněné,
bubliny, které rostou s textem, popisky (rámeček + bublina), rámečky, kroužky, čísla kroků ①②③, zvýrazňovač,
značky ✓ ✗ ! ?, nadpisy, tvary z galerie, zvýraznění oblasti a zakrytí citlivých údajů. Bez vrstev, bez sítě, bez instalace.
Jedno exe (~0,7 MB) pro .NET Framework 4.8, který je součástí Windows 10 a 11.

**Stáhnout:** [Releases → průběžné sestavení](https://github.com/OndrejKaplan-DRM/Paint-Boy/releases/tag/prubezne) → `PaintBoy-win.zip` → rozbalit kamkoli → `PaintBoy.exe`

**Nejrychlejší cesta:** Ctrl+PrtSc (když Paint-Boy běží; klik vezme okno, tažení oblast), nebo Win+Shift+S → `PaintBoy.exe` (obrázek ze schránky se vloží sám) → `C` ořez → šipka (prostřední táhlo ji prohne), rámeček,
bublina nebo text → **Hotovo** (Ctrl+Enter): zkopíruje do schránky a uloží do `Stažené soubory\PaintBoyOut\PaintBoyPic-datum.png`
→ Ctrl+V v mailu nebo Teams. Klávesy: `A` šipka, `B` bublina, `Shift+B` popisek, `R` rámeček, `N` číslo, `V` ✓, `X` ✗.
Všechny klávesy a jejich přemapování: záložka **Zkratky** nahoře (Ctrl+K), nápověda F1.

**Další výřezy** (Soubor → Další výřezy): dlouhá stránka, která se sama posouvá a složí do jednoho obrázku, stejné místo znovu
(Shift+PrtSc), výřez se zpožděním na otevřené nabídky.

**Nevíš, kde co je?** Ctrl+F a napiš, co chceš udělat („rozmazat“, „zmenšit“, „razítko“). Všechno nastavení: Ctrl+,

**Nic se nepřepíše omylem:** Ctrl+S u otevřeného souboru uloží vedle něj novou verzi (`foto_v02.0.png`), původní zůstane. Obrázek zahozený
odpovědí Ne jde den vrátit (Soubor → Vrátit zahozený obrázek).

**Řada Boy:** když vedle složky Paint-Boye leží PicsViewer, OCR-boy nebo PDF-boy, najdou se samy (Soubor → Otevřít v…).

| Co hledáš | Kde |
|---|---|
| Zadání doslova a jak ho čtu | [docs/ZADANI.md](docs/ZADANI.md) |
| Rešerše: co lidi u kreslítek používají, oceňují a co jim vadí | [docs/RESERSE.md](docs/RESERSE.md) |
| Funkce, nástroje a klávesy | [docs/FUNKCE.md](docs/FUNKCE.md) |
| Co je hotové, co ověřené a kde (Linux, Windows), kde začít příště | [docs/STAV.md](docs/STAV.md) |
| Co se dělá dál | [TODO.md](TODO.md) |
| Pravidla pro vývoj (i pro AI sešny) | [CLAUDE.md](CLAUDE.md) |
| Proč je to takhle, slepé uličky | [.std/journal.jsonl](.std/journal.jsonl), výtah [.std/digest.md](.std/digest.md) |
| Výsledky z Windows (testy, snímky okna, časy startu) | větev [ci-results](https://github.com/OndrejKaplan-DRM/Paint-Boy/tree/ci-results/out) |

## Sestavení

```text
python build.py             # dist/PaintBoy (kontrola velikosti < 10 MB)
python build.py --test      # testy jádra (Linux přes Mono, Windows přímo)
python build.py --selftest  # zkouška ve skutečném okně, snímky do out/selftest
python build.py --zip       # dist/PaintBoy-win.zip
```

Potřebuje .NET SDK 8+ (`dotnet`), v Linuxu navíc `mono-complete`, `libgdiplus` a `xvfb-run`. Sestavení pro Windows a zkoušku
na Windows dělá GitHub Actions po pushi do `main` (`.github/workflows/build.yml`).

Licence MIT. Zadání a zkoušení Ondřej Kaplan, kód Kristína (Claude).

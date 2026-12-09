# Lekce Paint-Boy (ověřené)

- [Mono/libgdiplus] `LockBits` podoblasti zapisuje na špatné místo (300 z 300 pixelů), čtení podoblasti je v pořádku; zamykat celý obraz a posun počítat ručně. Nový `Bitmap` má DPI 0, `SetResolution(0, 0)` hází. (zkouška /tmp/lk 2026-12-09, `Raster.Lock`, `Raster.Dpi`)
- [historie po oblastech] Každý objekt musí kreslit jen uvnitř `Bounds()`; stín rozmazaný trojím krabicovým filtrem sahá 3 × poloměr. Hlídá `TestObjectsStayInsideBounds` – nový druh objektu do něj přidat. (2026-12-09)
- [CI na Windows, Python] Výpis češtiny do konzole v cp1252 shodí skript: `sys.stdout.reconfigure(encoding="utf-8")` a `PYTHONUTF8=1` dát do každého nového build skriptu hned. Lekce z PDF-boy se v novém repu neuplatnila sama. (běh 48303388335)
- [vývoj WinForms v Linuxu] Mono + Xvfb stačí na testy jádra i samotest okna (logika, historie, soubory), ale vzhled (písma, skrývání ToolStripControlHost) se liší: o vzhledu rozhodují snímky z Windows CI. (2026-12-09)

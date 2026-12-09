# Lekce Paint-Boy (ověřené)

- [Mono/libgdiplus] `LockBits` podoblasti zapisuje na špatné místo (300 z 300 pixelů), čtení podoblasti je v pořádku; zamykat celý obraz a posun počítat ručně. Nový `Bitmap` má DPI 0, `SetResolution(0, 0)` hází. (zkouška /tmp/lk 2026-12-09, `Raster.Lock`, `Raster.Dpi`)
- [historie po oblastech] Každý objekt musí kreslit jen uvnitř `Bounds()`; stín rozmazaný trojím krabicovým filtrem sahá 3 × poloměr. Hlídá `TestObjectsStayInsideBounds` – nový druh objektu do něj přidat. (2026-12-09)
- [CI na Windows, Python] Výpis češtiny do konzole v cp1252 shodí skript: `sys.stdout.reconfigure(encoding="utf-8")` a `PYTHONUTF8=1` dát do každého nového build skriptu hned. Lekce z PDF-boy se v novém repu neuplatnila sama. (běh 48303388335)
- [vývoj WinForms v Linuxu] Mono + Xvfb stačí na testy jádra i samotest okna (logika, historie, soubory), ale vzhled (písma, skrývání ToolStripControlHost) se liší: o vzhledu rozhodují snímky z Windows CI. (2026-12-09)
- [GDI+ ve Windows vs. Mono] `CompositingQuality.HighQuality` míchá poloprůhlednou barvu s gamou jen ve Windows: 50 % černé na bílé = 188, v Mono 128. Kde má průhlednost dát přesné % (ztmavení okolí, měřené testy), kreslit s `AssumeLinear`. (CI běh 48345069277 spadl na 188, 48345489821 po opravě prošel; `SpotlightObj.Paint`, `TestSpotlightDimsOutside`, 2026-12-09)
- [testy WinForms v Mono bez displeje] Cokoli, co sáhne na `Cursors` (táhla objektů), shodí `XplatUI`; testy jádra pouštět v Linuxu přes `xvfb-run` (build.py to dělá sám, když chybí DISPLAY). (2026-12-09)


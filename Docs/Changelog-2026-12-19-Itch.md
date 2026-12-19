# AfroPenguin: changelog 2026-12-19, tonight's builds on itch.io (#ITCH-UP9)

### Summary
```
itch.io: tonight's builds uploaded in place, no devlog (#ITCH-UP9)
```

### Description
Leo, 2026-12-19: "anda actualizando todo MENOS BIO SIEGE Y RACER X. TODOS." then "podes subir Racer X tambien".

- **Uploaded:** the four zips Leo built after midnight in `Builds/` (`AfroPenguin v3.0 (Windows / Mac / Linux / Web).zip`) are on https://osakastudios.itch.io/afropenguin. Same names, so itch replaced each row in place; Windows, macOS and Linux kept their platform ticks.
- **Web:** itch drops the "played in the browser" tick on a replace; ticked again, then Save. Frame 960 x 540 kept. The public page plays the new upload (id 21606436).
- **No devlog.** Screenshots unchanged; same version number.
- **Last update:** Leo, "19 deben decir si las subiste el 19": the page says "Última actualización: 19 de diciembre de 2026" / "Last update: December 19, 2026" (live, checked on the public page); the page copies in `Marketing/Itch.io Page/` too.
- **How:** Leo's Chrome, the web uploader (Edit project > Upload files), never butler. The zips are over 10 MB, so a local server on 127.0.0.1 served only these zips to https://itch.io for the upload, and was stopped after.
- **Checked before:** every zip opens with no CRC error and holds one folder; the Mac zip has its permissions .txt; the Web zip has index.html; ProjectSettings has the same version.
- **Checked after:** the edit page lists the four rows dated today with their platforms; the public page lists the three downloads and its game frame points at the new Web upload. Not played; Mac and Linux not run.
- **To undo:** upload older zips again with the same names.

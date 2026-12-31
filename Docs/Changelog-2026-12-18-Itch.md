# AfroPenguin: changelog 2026-12-18, v3.0 on itch.io with a devlog (#ITCH-UP5)

### Summary
```
itch.io: v3.0 uploaded (v2.0 hidden), frame 960 x 540, 16:9 screenshots, Last update December 18, devlog 01 (#ITCH-UP5)
```

### Description
Leo, 2026-12-18: "subir a itch todos los juegos de nuevo, actualizar la pagina, notas (devnotes) si hace falta ... NO RENOMBRAR zips ... CHECKEA que tengan sentido, anden"; only the zips he left in `Builds/`.

- **Uploaded:** the four v3.0 zips built on 2026-12-18 (Windows 12:28, Mac 12:31, Linux 12:43, Web 13:05) on https://osakastudios.itch.io/afropenguin, as new rows with their platforms ticked and the Web one played in the browser. The **v2.0 rows are hidden, not deleted**.
- **Frame:** the embed was 1024 x 768 (4:3); now **960 x 540**, the game's 16:9 web size.
- **Screenshots:** Screenshot 01 - 05 (1920 x 1080, #AFRO-SHOTS1) are on the page in order. The three 2021 ones were downloaded from itch first and saved as `Marketing/Itch.io Screenshots/AfroPenguin - Screenshot 2021 - 01 / 02 / 03 (Not Used)`, then deleted from the page. Screenshot 02 is 3.3 MB and itch takes 3 MB at most: a lossless re-compressed copy (2.89 MB, same pixels) went up; the file in the repo is unchanged.
- **Page:** "Last update" says December 18, 2026 in both languages (`Marketing/Itch.io Page/Description (itch).html` and `Description.html`; the backup in the marketing hub too).
- **Devlog:** `Marketing/Itch.io Devlogs/AfroPenguin - Devlog 01 (2026-12-18, ES-EN).md`, posted as an Update with the v3.0 downloads attached: https://osakastudios.itch.io/afropenguin/devlog/1878744/afropenguin-v30-los-botones-del-final-ya-abren-lo-que-dicen-the-end-screen-buttons-finally-open-what-they-say (the end-screen button names checked in `06 - Level 01`).
- **How:** the web uploader (Edit project > Upload files), never butler, so the downloads keep Leo's file names. The zips were served for a few minutes from 127.0.0.1 (CORS only for https://itch.io) and handed to itch's own file picker; the server was stopped after.
- **Checked before uploading:** the four zips open with no CRC error and hold one folder each (the Mac one with its permissions .txt); the version in ProjectSettings is 3.0, the same as the zip names; the Windows build ran 25 s headless with no exception and logged version 3.0; the Web build loaded to its first screen from a local server with no console error. **Checked after:** the public page lists the three downloads, the web game loads in its frame, and the date says December 18, 2026 in both languages. The page shows the five new screenshots. Not played beyond the first screens; the Mac and Linux builds were not run.
- **Noticed, not changed:** the main menu shows QUIT in the web build too, where it does nothing; and a "W.I.P." badge on the menu of a released game. For Leo.
- **To undo:** unhide the v2.0 rows and hide the v3.0 ones, frame back to 1024 x 768, the 2021 screenshots from the (Not Used) files, date back to December 13, 2025; the devlog can be unpublished from its edit page.

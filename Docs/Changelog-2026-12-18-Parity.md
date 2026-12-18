# AfroPenguin: changelog 2026-12-18, every game the same: web settings, README Marketing

### Summary
```
Web Gzip + decompression fallback and memory 32 like every game (#WEB-GZIP1, #WEB-MEM1); README Marketing section complete (#MARKETING-README1)
```

### Description
Leo, 2026-12-18: "yo quiero siempre que todos los proyectos queden bien parejos en todo lo que se pueda", and on the open choices "Lo que vos digas".

- **Web compression the same in every game (#WEB-GZIP1).** Player Settings > Publishing Settings (WebGL): **Gzip + Decompression Fallback on**, in all 8 Osaka Studios games (Racer X, Akuma No Yoru and Noir Storm were Brotli; every game but Oki had the fallback off). With the fallback the page loads on any host, whether or not it sends `Content-Encoding`; Gzip unpacks fast in the browser when it has to. The download is a little bigger than Brotli. Nothing changes in Unity or in the desktop builds.
- **Web memory 32 (#WEB-MEM1).** `webGLMemorySize` 16 -> 32, like the other games (the initial heap; it still grows as needed).
- **README: Marketing section (#MARKETING-README1).** `Docs/README.md` has the same "Marketing" section as every game: the itch.io address and what each `Marketing/` folder holds. The index of all games is in the studio's marketing backup.

- **Checked:** the settings files (one line each, Unity closed). Not built: the next web build is the test. **If it fails:** a web page that stays on the loading bar or says it cannot decompress: Publishing Settings > Compression Format back to what it was, or Decompression Fallback off. **To undo:** the lines above.

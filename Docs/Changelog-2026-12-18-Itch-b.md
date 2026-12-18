# AfroPenguin: changelog 2026-12-18, no W.I.P. badge; old files gone (#AFRO-WIP1, #ITCH-UP6)

### Summary
```
Main menu without the W.I.P. badge (#AFRO-WIP1); Screenshot 02 under itch's 3 MB; the old v2.0 files deleted from itch and the 2021 screenshots deleted (#ITCH-UP6)
```

### Description
Leo, 2026-12-18, on the itch report: "Podriamos sacar el WIP sin duda", "[la captura 02] hay que editarla tonce", "Stranded y Afro borralos. Al pedo los viejos. Por qué querria algo viejo???".

- **W.I.P. badge (#AFRO-WIP1):** `01 - Main Menu` > `Sub Text` (the blue badge with "W.I.P." under the title, an Image + Button with a text child) is saved **off** (`m_IsActive: 0`, one line, edited with Unity closed). Nothing else points at it (only its parent's child list); a Button that is off is skipped by the menu navigation. **Needs a rebuild** to reach the downloads: the four v3.0 zips, same names.
- **Screenshot 02:** was 3.3 MB, over itch's 3 MB limit. Now the lossless re-compressed copy, 2.89 MB, the same pixels (checked image against image: no difference). It is the copy already on the page.
- **itch.io:** the four hidden v2.0 uploads (Windows, Mac, Linux, and the web one, "AfroPenguin v2.0 (HTML).zip") are **deleted**, so only v3.0 is left (the web one still played in the browser). Deleted uploads cannot come back.
- **Old screenshots:** the three 2021 ones saved this afternoon as "(Not Used)" are deleted here and in the marketing backup (they stay in git history).
- **Checked:** the scene diff (one line); the edit page after a reload lists only the four v3.0 files. Not played: the menu without the badge is seen in the next build.
- **To undo:** `Sub Text` back on; the 2021 screenshots from git history (commit 19229b6). The v2.0 uploads cannot be restored, only uploaded again from an old build.

## Rebuilt and uploaded (2026-12-18, evening)

- Leo rebuilt the four v3.0 zips with the badge off (Windows 18:40, Mac 18:43, Linux 18:44, Web 18:48), same names, so they replaced the v3.0 rows on itch in place (platforms kept, 172 / 182 / 188 / 153 MB). The web one is ticked again as played in the browser; frame 960 x 540.
- **Checked:** the zips open with no CRC error, one folder each (Mac with its permissions .txt), web files gzip; the Windows build ran 30 s headless to the Main Menu with no exception, version 3.0; the web build from a local server shows the menu without the badge; the public itch page lists the three downloads and its embedded game reaches the menu without the badge. Not played further; Mac and Linux not run.

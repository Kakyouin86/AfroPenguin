# AfroPenguin: changelog 2026-12-16 (d), icons, credits and names (#SOCIAL1, #CREDITS-LEO2, #APP-ID1)

### Summary
```
Icons to Leo's pages (#SOCIAL1); credits with Osaka Studios (#CREDITS-LEO2); names (#APP-ID1)
```

### Description
```
ICONS (#SOCIAL1). Leo: the icons of his pages in every game, the same way.
- Main menu: three icons at the bottom right: osakastudios.itch.io, Instagram and YouTube. Mouse only.
- New settings asset, AfroPenguinSettings (Tools > AfroPenguin Settings): Social Icons = Hidden or Shown, live, as in his other games. Which ones, their order and their links: (e).
CREDITS (#CREDITS-LEO2). The menu said "Creado por: Leonardo J. Monge" and his personal e-mail. Now "(OsakaStudios.Itch.Io)", as in every game.
NAMES (#APP-ID1). Player Settings: the identifier (it goes inside the Mac build) is now com.OsakaStudios.AfroPenguin; it was one with Leo's personal e-mail in it, and "AfronPenguin". The two Windows Store names, left over from a template, say the game's name. The folder of the saves and options does not change: nobody loses anything.
```

- **Checked:** compiles with 0 errors; the screen drawn in Unity with the icons shown. Only new objects entered the scene. Not tried in Play.
- **To undo:** revert the scene and `ProjectSettings.asset`; delete `MenuSocialLink.cs`, `MenuSocialLinksVisibility.cs`, `AfroPenguinSettings.cs`, its menu, `Assets/Resources/AfroPenguinSettings.asset` and `Assets/UI/Social`.

### To test (Leo)
- [x] OK (Leo, 2026-12-16: "Resto todo OK"). The icons: see changelog (e). The credit line has no e-mail.

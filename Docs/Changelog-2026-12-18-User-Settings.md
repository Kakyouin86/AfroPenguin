# Changelog 2026-12-18: UserSettings no longer versioned

### Summary
```
Unity's UserSettings folder (this computer's editor preferences) is ignored by git, as in every other game (#GIT-USERSETTINGS1)
```

### Description
Leo, 2026-12-18, on `UserSettings/EditorUserSettings.asset` showing as changed in GitHub Desktop: "y est?". It is Unity's own editor preferences for this computer (the recently opened scenes, written as hex, the last folders used); Unity rewrites it every time a scene is opened, so it showed as changed after every session. Unity's own template ignores the folder, and so did every other Osaka Studios game; this one had it versioned. Now `.gitignore` has `/[Uu]ser[Ss]ettings/` and the file is out of the repository (`git rm --cached`): the copy on disk stays, Unity keeps using it, and git no longer sees it.

- **Files:** `.gitignore`, `UserSettings/EditorUserSettings.asset` (removed from git only).
- **Checked:** `git check-ignore` lists the file as ignored; `git status` clean after the commit.
- **If it fails:** the file shows as changed again: check that the `.gitignore` line is there and that `git ls-files UserSettings` lists nothing.
- **To undo:** remove the line from `.gitignore` and `git add -f UserSettings/EditorUserSettings.asset`.

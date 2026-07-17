# Rootbound — Save System & Lives: what it does + manual setup

The robust local save layer + lives system is **implemented and headless-verified**. This note
covers what runs automatically vs. the few Editor/Android steps a human must do.

## What the code already does (no wiring needed)
- **All progress is saved to one integrity-checked local file** (`rootbound_save.json` in
  `Application.persistentDataPath`): level unlocks/stars/best-moves, coins, **resume point**
  (`currentLevel`), **power-up inventory**, **lives**, settings, stats, and a per-user `playerId`.
- **Robustness like the big studios:** atomic writes (temp → `File.Replace`), a `.bak` backup with
  **auto-recovery** if the main file is corrupt/tampered, an **HMAC integrity check**, and
  **schema migration** so future fields never wipe an old save.
- **Autosaves on app background** (`OnApplicationPause`/`OnApplicationFocus`/`OnApplicationQuit`)
  and on every change — the mobile-critical part, since phones kill apps rather than quit them.
- **Lives/hearts:** 5 hearts; failing a level costs one; hearts **regenerate over real time**
  (30 min each) even while the app is closed; at 0 hearts, entering a level is blocked.

## Manual Editor steps (small)
1. **SaveManager** object: assign its **`Catalog`** field (the `LevelCatalog` asset). *(Already in
   `ROOTBOUND_M1_SETUP.md` step 5.)* Its lives/boosters/settings all work off this.
2. **Add an `OutOfLives` screen** under `ScreensCanvas` (same recipe as the other screens; set the
   screen `Id` = **OutOfLives**, keep it **last** in the child list as a modal with a full-screen
   raycast-blocking image). Add script `OutOfLivesScreen` and wire: `Game Flow`, `Save Manager`,
   `Timer Text` (TMP), and the `Wait` / `Watch Ad` / `Menu` buttons.
3. **(Optional) Hearts display:** drop a `HeartsView` on the Main Menu / Level Select / HUD and wire
   `Save Manager`, `Count Text`, `Timer Text` to show "4/5" + the refill countdown.
4. **GameFlow** already references `Save Manager` — no new wiring; it now gates on lives, spends a
   heart on loss, saves the resume point, and records win stats.

## Android Auto Backup (free no-login cloud restore)
- **On by default, nothing to configure:** Android's `allowBackup` defaults to true, so the save
  file is backed up to the user's Google Drive and restored on reinstall/new device automatically —
  no code, no login. Our save has no device-bound data that must be excluded, so the defaults are fine.
- **Custom data-extraction rules are optional and NOT set up** (they aren't needed). Note: raw
  `Assets/Plugins/Android/res/` is **obsolete in Unity 6** and breaks the Android build — so if you
  ever want explicit rules, add them via a proper **Android Library plugin** (a `*.androidlib` folder
  with its own manifest + `res/`), not a bare `res/` folder, then reference them from a Custom Main Manifest.
- **Later milestone:** Google Play Games "Saved Games" (silent Google sign-in, true cross-device
  sync) plugs in behind `ISaveStore` as a cloud decorator, local file staying source of truth.

## Verify
- **Headless (already passing):** `Rootbound ▸ Run Self-Test` (or the batch `-executeMethod
  PipeFlow.EditorTools.RootboundSelfTest.RunAll`) covers the full save round-trip, HMAC-tamper →
  `.bak` recovery, v1→v2 migration, and lives-regeneration math.
- **In Play mode:** earn coins / fail a level → background the app (Editor: click off Play, or on
  device press Home) → relaunch → state persisted, a heart lost and refilling; burn all 5 hearts →
  the OutOfLives modal blocks level entry and counts down.
- **On device:** uninstall + reinstall a signed build with a Google account → progress restored (Auto Backup).

# Rootbound — Milestone 1 Setup Guide (manual Unity Editor steps)

All the M1 **runtime code is written**. This guide is the hands-on Editor assembly that
brings it to life — the part that can't live in scripts (scene hierarchy, Inspector
wiring, package/resource imports). Follow it top to bottom once; afterward the whole
flow (**Splash → Main Menu → Level Select → Gameplay → Win/Lose → Next**) runs.

> Project opens at `PipeFlowGame/PipeFlowGame/` (the nested folder).
> Estimated time: ~45–60 min the first time.

---

## 0. First-time config (do these once)

1. **Open the project** in Unity 6.5 and let it compile. Fix nothing — if the Console
   shows compile errors, tell me; otherwise continue.
2. **Import TMP Essentials:** `Window ▸ TextMeshPro ▸ Import TMP Essential Resources`.
   (New UI uses TextMeshPro. Without this, TMP text renders with a missing font.)
3. **Portrait is already locked** in `ProjectSettings.asset` (done in code). Confirm in
   `Edit ▸ Project Settings ▸ Player ▸ Resolution and Presentation` → Default Orientation = **Portrait**.
4. **Generate the starter catalog:** menu **`Rootbound ▸ Create Starter Catalog`**.
   This creates `Assets/Levels/LevelCatalog.asset` (3 copies of TestLevel01 so "Next" works).
   - If it errors that TestLevel01 is missing, first run `PipeFlow ▸ Build Test Level Asset`.
5. *(Optional, deferred)* PrimeTween for juice is an M6 concern — **not needed for M1**.

---

## 1. Scene skeleton

Work in a copy so the original stays intact: duplicate `Assets/Scenes/SampleScene.unity`
→ rename to **`Rootbound.unity`**. Open it. Then set `File ▸ Build Profiles` (or Build
Settings) so **Rootbound** is the single enabled scene.

Keep the existing **Main Camera**, **GridRoot** (has `GridManager`), and **LevelController**
objects. You'll remove the old `HUDCanvas`/`HudController` later (step 4f).

### 1a. Add an EventSystem (critical — UI is dead without it)
`GameObject ▸ UI ▸ Event System`. Select it: if the added module is "Standalone Input
Module", **Replace** it with **Input System UI Input Module** (button in the Inspector) —
this project uses the new Input System exclusively.

### 1b. Create the canvases
Create four `GameObject ▸ UI ▸ Canvas` objects. For **each**, set the `Canvas` component
`Render Mode = Screen Space - Overlay`, and on the `Canvas Scaler` set:
`UI Scale Mode = Scale With Screen Size`, `Reference Resolution = 1080 × 1920`,
`Match = 0` (Width). (Same as the existing HUDCanvas — you can copy that component.)

| Canvas name       | Sort Order | Purpose                                  |
|-------------------|-----------:|------------------------------------------|
| `BackgroundCanvas`| 0          | Forest/soil art behind menus (optional in M1) |
| `ScreensCanvas`   | 10         | Holds all six screens                    |
| `OverlayCanvas`   | 100        | Holds the Curtain (fade-to-black)        |

---

## 2. Managers

Create an empty `GameObject` named **`[Managers]`** at the scene root, and add four empty
children, each with the matching component:

| Child object       | Add component        |
|--------------------|----------------------|
| `SaveManager`      | `SaveManager`        |
| `ScreenManager`    | `ScreenManager`      |
| `GameFlow`         | `GameFlow`           |
| *(PowerUpController — skip until M4)* | —      |

You'll fill their Inspector references in step 5, after the screens exist.

Also add **`CameraFramer`** to the **Main Camera** object, and a **Curtain** under
`OverlayCanvas` (step 3).

---

## 3. Curtain (fade-to-black between levels)

Under `OverlayCanvas`: `GameObject ▸ UI ▸ Image`, name it **`Curtain`**.
- Rect: anchor **stretch/stretch**, all offsets 0 (full screen). Color = **black**, alpha 255.
- Add component **`Canvas Group`**.
- Add component **`CurtainOverlay`** (it auto-hides itself at Awake).

---

## 4. The six screens

Each screen is a full-screen panel under **`ScreensCanvas`** with this recipe:

> **Recipe per screen:** empty `GameObject ▸ UI ▸ Image` (or empty RectTransform),
> anchor **stretch/stretch**, offsets 0. Add **`Canvas Group`**. Add **`SafeAreaFitter`**
> (put it on the panel root or an inner "Content" child that holds the actual UI). Add the
> screen's script. Set the script's **`Id`** dropdown to the matching `ScreenId`.
> **Leave the GameObject active** — visibility is controlled by the CanvasGroup, not the
> active flag. ScreenManager hides them all at startup.

> **Two ordering rules that matter:**
> 1. **Modals last.** In the `ScreensCanvas` child list, order the panels so **`WinScreen`
>    and `LoseScreen` are the last two children** — later siblings draw on top, so modals
>    must sit above the base screens both visually and for input.
> 2. **Modals need a full-screen raycast blocker.** `WinScreen`/`LoseScreen` roots should be
>    an `Image` (a dim/dark panel is ideal) with **Raycast Target ON**, covering the screen —
>    this both dims the game and stops taps leaking to the grid behind them.
> 3. **HUD labels shouldn't eat taps.** On the `GameplayHudScreen` TMP texts (Moves, Level,
>    Goal), turn **Raycast Target OFF** so tapping near them still rotates the tile beneath.

Build these six panels:

### 4a. `SplashScreen` — Id = **Splash**
- Script: `SplashScreen`. Add a title `TextMeshPro - Text (UI)` "ROOTBOUND" (center). Done.

### 4b. `MainMenuScreen` — Id = **MainMenu**
- Script: `MainMenuScreen`.
- Add a **Button** "PLAY" (TMP label). Add a TMP text for coins (top corner).
- Wire script fields: `Game Flow` → `[Managers]/GameFlow`; `Save Manager` → `[Managers]/SaveManager`;
  `Play Button` → the PLAY button; `Coins Text` → the coins TMP.

### 4c. `LevelSelectScreen` — Id = **LevelSelect**
- Script: `LevelSelectScreen`.
- Add **3 Buttons** "1", "2", "3" (a vertical row is fine for M1) and a **Back** button.
- Wire: `Game Flow` → GameFlow; `Save Manager` → SaveManager; `Back Button` → Back;
  `Level Buttons` → set **Size = 3** and drag buttons **in order** (element 0 = level "1",
  1 = "2", 2 = "3"). Element index **is** the global level index.

### 4d. `GameplayHudScreen` — Id = **GameplayHud**
- Script: `GameplayHudScreen`. **This panel must be transparent** (no opaque background)
  so the world-space grid shows through it. If you used an Image root, set its alpha to 0
  or delete the Image component.
- Add TMP texts: **Moves** (top-left), **Level label** (top-center), **Goal** "0/1"
  (top-right). Add a small **Back/Menu** button.
- Wire: `Game Flow` → GameFlow; `Level Controller` → the `LevelController` object;
  `Moves Text`/`Level Label`/`Goal Text` → the three TMP texts; `Back Button` → the button.

### 4e. `WinScreen` — Id = **Win**  (modal — opaque, full-screen dim is fine)
- Script: `WinScreen`.
- Add TMP **Title** and TMP **Stars**, plus **Next**, **Replay**, **Menu** buttons.
- Wire: `Game Flow` → GameFlow; `Title Text`/`Stars Text` → the TMPs; the three buttons.

### 4f. `LoseScreen` — Id = **Lose**  (modal)
- Script: `LoseScreen`.
- Add a title "Out of moves", plus **Retry** and **Menu** buttons.
- Wire: `Game Flow` → GameFlow; `Retry Button`/`Menu Button`.

**Then delete the old `HUDCanvas`** (with `HudController`, `MovesText`, `WinPanel`,
`LosePanel`) — `GameplayHudScreen` replaces it. (`HudController.cs` can stay on disk.)

---

## 5. Fill in the Manager references

Select each manager and set its Inspector fields:

**`SaveManager`**
- `Catalog` → `Assets/Levels/LevelCatalog.asset`

**`ScreenManager`**
- `Transition Duration` → 0.25 (default is fine). *(It auto-discovers the screens.)*

**`CameraFramer`** (on Main Camera)
- `Cam` → Main Camera; `Grid Root` → the `GridRoot` object; `Cell Size` → **1** (match GridManager);
  leave `Top Band` 0.27 / `Bottom Band` 0.12 for now.

**`LevelController`**
- Confirm `Grid Manager` → GridRoot's `GridManager`. **Uncheck `Auto Start On Play`** on this
  GameFlow-driven LevelController — it defaults **ON** (so standalone scenes like SampleScene play
  immediately), but in the menu flow GameFlow must choose the level after Splash/Menu, or the level
  would build before the menu shows.

**`GameFlow`** — the hub:
- `Screen Manager` → ScreenManager
- `Level Controller` → LevelController
- `Grid Manager` → GridRoot's GridManager
- `Camera Framer` → Main Camera's CameraFramer
- `Catalog` → `LevelCatalog.asset`
- `Save Manager` → SaveManager
- `Curtain` → `OverlayCanvas/Curtain`
- `Coins Per Win` → 20, `Splash Seconds` → 2.5

---

## 6. Play-test checklist (M1 "done")

Press **Play** and verify:
1. **Splash** fades in, then after ~2.5s auto-advances to **Main Menu**.
2. **PLAY** → **Level Select** (crossfade).
3. Tap **1** → curtain fade → the **grid appears, framed and centered** with the HUD over it.
4. Rotate logs to route water well → seed. **Moves** counts down; **Goal** flips to `1/1`.
5. On connect → **Win** modal with stars. **Next** → level "2" loads (same layout for now).
6. Fail one on purpose (burn all moves) → **Lose** modal → **Retry** rebuilds the level.
7. Quit Play, re-enter, `PLAY`: level **2** (and 3) are now **unlocked**; level select shows it.
   Confirm the save file exists at `Application.persistentDataPath/rootbound_save.json`.
8. **Responsive:** in the Game view, switch aspect (e.g. add a 1080×2340 and a 3:4 resolution) —
   the grid stays fully visible between the top HUD and bottom of screen.

If any step misbehaves, note which one — most issues at this stage are a missing Inspector
reference or a screen `Id` set wrong.

---

## What's intentionally deferred (later milestones)

- **M2:** real scrollable level map (catalog-driven `LevelNode` prefab, per-world sections,
  star display on nodes) replacing the 3-button stub; authoring real levels.
- **M3:** GOAL/WATER cards + star preview matching the mockup, real animated Win/Lose panels.
- **M4:** Shovel / Water Drop / Hint power-ups + the bottom power-up bar.
- **M5:** safe-area polish across notch devices.
- **M6:** real art (sliced sprites, `TileSpriteSet`), atlas, PrimeTween juice.
- **M7:** audio, settings, ads/IAP.

See `~/.claude/plans/resaerch-the-ui-for-mighty-toast.md` for the full roadmap.

# Rootbound (repo: PipeFlowGame) — Claude Code Project Context

## Project Overview
A grid-based **pipe/root-connection puzzle** for mobile, working title **"Rootbound."**
The player rotates tiles to route water from a source (a stone well) to a goal (a seed)
within a limited number of moves; solving a level grows a tree above ground. Mechanically
it's a Plumber/Infinity-Loop-style pipe puzzle **re-skinned as a nature/ecosystem theme**,
wrapped in a **Candy-Crush-style shell**: animated splash → main menu → scrollable
level-select (worlds, locked/unlocked/completed, stars) → gameplay → win/lose, with
persistent progress, power-ups, and juicy transitions. Approved visual target:
repo-root `ChatGPT Image Jul 15, 2026, 12_16_23 PM.png`.

The pipe **engine already works**; the current effort is building the polished shell and
content pipeline on top of it — not rewriting the mechanic.

## Tech Stack (verified — keep accurate)
- **Engine:** Unity **6.5 (6000.5.3f1)**  ← not 2022.3; do not assume old APIs.
- **Language:** C#  ·  **Render pipeline:** URP **17.5** (currently the **3D** Universal
  Renderer from the blank template — migrating to the **URP 2D Renderer** is a planned
  size/perf task, see Performance).
- **Input:** new **Input System** only (legacy input disabled).  **UI:** UGUI 2.5 (TMP
  bundled; import "TMP Essentials" once).  **No tween lib yet** (PrimeTween planned for M6 juice).
- **IAP:** removed for now — the un-configured template package (`com.unity.purchasing`) threw a
  startup `OverflowException`; re-add it at M7 when building monetization.  **Removed unused template
  packages** (AI Assistant/Inference/Navigation, Multiplayer Center, Visual Scripting, XR legacy,
  Analytics, Collab) to fix editor-startup errors and shrink the build.  **Target:** Android → **AAB**
  on Google Play. Bundle id `com.rootbound.game`, portrait-locked.

## Project Layout
> Git repo root is `PipeFlowGame/`; the **Unity project is nested one level down** at
> `PipeFlowGame/PipeFlowGame/`. All asset paths below are inside the nested project.
```
Assets/Scripts/
  Core/     PipeDir, PipeTile, FlowSolver, GridManager, LevelController, TileVisual,
            TileSpriteFactory, CameraFramer
  Levels/   LevelData, LevelCatalog, StarRating   (+ TestLevel01.asset in this folder;
            the catalog asset lives at Assets/Levels/LevelCatalog.asset — data outside the code folder)
  Save/     SaveData, SaveManager (facade), ISaveStore, LocalFileSaveStore, SaveIntegrity,
            SaveMigrations, LivesSystem   ← robust local save + lives (done, 65/65 self-test)
  App/      GameFlow, ConnectivityService
  UI/       ScreenManager, UIScreen, ScreenTransition, CurtainOverlay, SafeAreaFitter, HeartsView,
            Screens/{Splash,MainMenu,LevelSelect,GameplayHud,Win,Lose,OutOfLives}Screen, HudController(legacy)
  PowerUps/ (empty — M4)      Art/ (M6, TileSpriteSet)
  Editor/   RootboundEditorTools, RootboundSelfTest, TestLevelBuilder, RootboundSceneBuilder
Assets/Scenes/  Rootbound.unity (playable shell — in Build Settings), SampleScene.unity (engine sandbox)
Assets/Levels/  LevelCatalog.asset       Assets/TextMesh Pro/  (TMP Essentials, imported)
```

## Current Status
**Milestone 1 (end-to-end flow shell) + a robust local save/lives layer are written and VERIFIED**
(compile clean; `Rootbound ▸ Run Self-Test` = 65/65 logic assertions pass). The save system
persists all progress to an integrity-checked (HMAC), atomic, `.bak`-auto-recovering, migrating
local JSON file, autosaves on `OnApplicationPause`, and includes a full **lives/hearts** system
(timestamp-based regen). No-login cloud restore via **Android Auto Backup** now (Google Play Games
Saved Games later). See `ROOTBOUND_SAVE_SETUP.md`. **Scene wiring is now DONE**: the playable
`Assets/Scenes/Rootbound.unity` is built and fully Inspector-wired by the one-click Editor tool
**`Rootbound ▸ Build Full Game Scene`** (`Editor/RootboundSceneBuilder`), which also creates
`Assets/Levels/LevelCatalog.asset` (3× TestLevel01) and imports TMP Essentials. `Rootbound.unity`
is the single scene in Build Settings; `SampleScene.unity` is preserved as the raw engine sandbox.
Open `Rootbound.unity` and press **Play** to run the full
Splash→Menu→LevelSelect→Gameplay→Win/Lose→Next loop with placeholder art. (The manual step-by-step
is still documented in `ROOTBOUND_M1_SETUP.md`; the tool replaces having to do it by hand.)

Roadmap (milestones — keep this line current each session):
- **M0** ✅ config (portrait lock, bundle id) · **M1** ✅ flow-shell code **+ scene wired & playable** (`Rootbound.unity` via `RootboundSceneBuilder`; TMP + catalog created)
- **M2** level catalog + scrollable level-map with real save states (replace 3-button stub)
- **M3** HUD to mockup (GOAL/WATER/stars, TMP), real Win/Lose panels · **M4** power-ups
  (Shovel/WaterDrop/Hint) · **M5** responsive polish + URP 2D renderer · **M6** art + juice
- **M7** audio, settings, monetization (ads/IAP), then publish + live-ops.

## Architecture
**Puzzle engine (Core — established, don't redesign):** `PipeTile` holds a `PipeDir` flags
bitmask (N/E/S/W) and rotates 90° CW on tap. `FlowSolver.Solve(grid, source)` is a static
flood-fill (source emits all sides; goal accepts any side) returning the wet tiles.
`GridManager` builds the runtime grid from `LevelData`, reads taps (Input System +
Physics2D raycast), re-solves after each move. `LevelController` owns moves/win/lose state
and fires events.

**Shell (new — M1):** single **persistent scene**; UI screens are `CanvasGroup` panels
(never SetActive-toggled) discovered and driven by `ScreenManager` (base screen + one modal).
`GameFlow` is the orchestrator: it sequences levels, reuses `LevelController.StartLevel(LevelData)`,
and maps domain events (win/lose) to screen changes. `LevelCatalog` (ScriptableObject, worlds
→ `LevelData[]`, flat global index) is the level source; `SaveManager` persists progress as
atomic JSON in `persistentDataPath`; `CameraFramer` fits any N×M grid to portrait with HUD
bands; `StarRating` scores stars from moves-used vs par.

**Principles (follow for all new systems):** event-driven (tiles fire events → grid reacts →
controller owns state → UI is purely reactive); **UI never drives gameplay logic**; extend
`FlowSolver`, never duplicate pathing; content is **data, not code**; decouple SDKs behind
interfaces (`ISaveService`/`IAdsService`/…) so gameplay never `#if`s on a vendor.
**Offline-first:** no network call is required to launch, play, or save (local file + device-clock
lives; verified — zero network APIs in scripts). Optional online features (ads, cloud sync) must
degrade gracefully — gate them on `ConnectivityService` and never block play/saving on connectivity.

## Coding Conventions
- PascalCase public / camelCase private; prefer `[SerializeField] private` over public.
- Cross-system comms via `Action` events, not direct refs, where practical.
- Comment **why**, not what, for anything non-obvious. **No magic numbers** — pull grid size,
  moves, thresholds from `LevelData`/`LevelController`, never hardcode.
- Dynamic text: `TMP_Text.SetText(...)` (not `.text = x.ToString()`) and only on change,
  never per-frame. Keep the flow-solve path allocation-free (cache & `Clear()` collections;
  no LINQ/string building in `Update` or the solver).

## Verification (how to actually test — Unity 6.5 is installed at the matching version)
- **Compile headless:** `"/Applications/Unity/Hub/Editor/6000.5.3f1/Unity.app/Contents/MacOS/Unity"
  -batchmode -nographics -quit -projectPath <nested> -logFile <log>` → grep log for `error CS`.
  (Close the Editor first — it locks the project.)
- **Run logic self-test:** same command with `-executeMethod PipeFlow.EditorTools.RootboundSelfTest.RunAll`
  (exit code 1 on failure). Covers PipeDir, FlowSolver, StarRating, LevelCatalog, SaveManager
  round-trip. In-Editor: menu `Rootbound ▸ Run Self-Test`.
- **Flow/scene** can only be verified by the Editor **Play** test (coroutines + wiring) — see the setup guide.
- Grow the self-test whenever you touch Core/Levels/Save logic. Consider EditMode tests + GameCI later.

---
## Large-studio practices, tailored to a solo dev (why: ship small, secure, fast — like the big casual studios, without their overhead)

### App size — cap the base, stream the rest (target base install < ~40 MB; must beat Play's 150 MB warning)
NOW (biggest wins, in order): (1) **Sprite Atlases** + **ASTC** (6×6 default, 4×4 hero, 8×8
backgrounds), **Max Size 2048**, **mipmaps OFF**, Read/Write OFF for all 2D. (2) **IL2CPP +
Managed Stripping = High** (+ a narrow `link.xml` only if reflection breaks), **Strip Engine
Code on**, **.NET Standard 2.1**. (3) **Disable unused built-in modules/packages** (3D & 2D
Physics if unused, Terrain, XR, Video, Cinemachine/Timeline/Visual Scripting) — one unused
package can double build size; **audit every third-party SDK** (an ad/analytics SDK can dwarf
all art). (4) **Audio:** Vorbis + Force-To-Mono; Streaming for music, Decompress-On-Load for
SFX; 22 kHz UI SFX. (5) Ship **AAB** with **R8 Minify (Release)**; ARM64 required. (6) **Static
TMP font atlas** (only glyphs used, ≤1024). (7) **Measure every build:** Editor Log size
breakdown + Build Report Inspector; fix the top-5 assets.
LATER: **Play Asset Delivery** (install-time for intro levels, fast-follow for the rest);
Addressables + remote CDN **only if** content grows large.
9-slice panels/buttons to delete bitmap art (already the plan).

### Security & Play compliance — the real risk is compliance, not cheating (offline single-player)
MUST (or the app gets removed): **privacy policy** (public URL + in-app, naming AdMob/Unity
Ads/IAP + Advertising-ID use); **accurate Data Safety form** (declare Advertising ID collected/
shared by the ad SDK); **`AD_ID` permission**; **Google UMP consent** for EEA/UK (`Update()` →
`LoadAndShowConsentFormIfRequired()` → gate ads on `CanRequestAds()`) + a re-consent entry;
CCPA/US-states via UMP; **target API 35 now, 36 before Aug 2026**; IARC content rating;
**decide target audience — recommend 13+/not-for-children** to avoid the Families/COPPA regime;
**use test ads, never click your own live ads** (non-appealable ban); **acknowledge IAP within
3 days** (Unity IAP does this on complete) or Google auto-refunds.
SHOULD (cheap, an afternoon): **HMAC-SHA256 + light obfuscation** on the save (detection, not
DRM — reject/reset on mismatch); **local IAP validation** via Receipt Obfuscator `GooglePlayTangle`
+ `CrossPlatformValidator`; keep IL2CPP; **no real secret in a string literal**; **keystore
hygiene** (Play App Signing, back up upload key ≥2 places, never commit); R8; `usesCleartextTraffic="false"`.
SKIP for now (overkill without a backend/shared economy): **Play Integrity API**, commercial
obfuscation/anti-tamper, full save encryption as anti-cheat, cert pinning, server-side receipt
validation. AdMob (Google Mobile Ads) is the recommended ad base; add mediation only after traffic.

### Performance — it's a turn-based grid puzzle; most generic mobile advice doesn't apply
NOW: **`Application.targetFrameRate = 30` + `vSyncCount = 0`** (60 fps just drains battery here;
use `OnDemandRendering` to throttle while the board is idle, full rate during tweens). **Disable
Physics2D simulation** (`simulationMode = Script`) — you don't simulate. **Incremental GC on**;
keep `FlowSolver` **allocation-free**. **Pool tiles** (`UnityEngine.Pool`); the **200-node
level-select MUST be a virtualized/recycling ScrollRect**, never 200 live nodes (this is the one
real UGUI stress point). **URP 2D Renderer** (no Light2D — bake glow into sprites). **Split HUD
canvases** (static vs the changing moves/water), **raycast-target OFF** on non-interactive UI,
CanvasGroup (not SetActive) for screens — all already the pattern.
LATER: Remote Config (Firebase/Unity) for difficulty/prices/events + A/B; Addressables/CDN or a
JSON-from-backend endpoint for server-driven level packs; service impls behind interfaces.
SKIP: Zenject (unmaintained — VContainer only if a DI need ever appears), DOTS/ECS, LOD/mesh/
instancing tuning, a heavy event bus early, 60 fps.

### Architecture direction (adopt lightly now)
~4 **assembly definitions** (Core / Gameplay / UI / Services) aligned to namespaces — faster
compiles + enforced dependency direction (and enables EditMode tests). A **composition root**
that news up services (skip a DI container until it hurts). A small **screen-flow FSM** (already
`ScreenManager`+`GameFlow`). **ScriptableObject-driven** levels/config (already `LevelData`/
`LevelCatalog`) — the on-ramp to remote content. Save behind `ISaveService` for later cloud save.

## What NOT to do
- Don't put Editor-only scene wiring / Inspector setup inside runtime scripts — flag it as a
  manual step for the human (see `ROOTBOUND_M1_SETUP.md`); use `Editor/` scripts for tooling.
- Don't introduce a new grid/pathing algorithm without checking `FlowSolver.cs` — extend it.
- Don't hardcode level content in code — it's data (`LevelData`/`LevelCatalog`).
- Don't call `GridManager.BuildGrid` without the built-in `ClearGrid` (grids would stack). Note
  `LevelController.autoStartOnPlay` defaults **ON** so a standalone scene (SampleScene) plays
  immediately; in the wired menu flow **uncheck it** on GameFlow's LevelController or the level
  builds before Splash/Menu. (Editor helper: `Rootbound ▸ Fix Test Scene` sets up SampleScene.)
- Don't target 60 fps, add Light2D, over-engineer DI/anti-tamper, or put secrets in strings.
- Don't ship without the MUST compliance list above (privacy policy + Data Safety + UMP consent).
- Save layer: don't add SQLite (the local file is source of truth), don't fight forward-clock
  life cheating (only clamp backward), treat HMAC as detection not DRM, and remember
  `OnApplicationPause` is the load-bearing save hook (mobile apps are killed, not quit).
- Don't assume Unity 2022 APIs — this is Unity 6.5.

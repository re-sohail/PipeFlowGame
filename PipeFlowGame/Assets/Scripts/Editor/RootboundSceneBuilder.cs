using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;
using PipeFlow.App;
using PipeFlow.Core;
using PipeFlow.Levels;
using PipeFlow.Save;
using PipeFlow.UI;

namespace PipeFlow.EditorTools
{
    /// <summary>
    /// One-click assembly of the full playable Rootbound shell scene
    /// (Splash → Main Menu → Level Select → Gameplay → Win/Lose/OutOfLives).
    ///
    /// This is the "manual Editor step" from ROOTBOUND_M1_SETUP.md turned into
    /// deterministic tooling: it builds the scene hierarchy and wires every
    /// Inspector reference through Unity's own APIs. Kept in Editor/ so nothing
    /// here ships in a build — it is authoring tooling, not runtime code.
    ///
    /// It starts from the proven SampleScene (correct URP camera, GridManager,
    /// LevelController) and adds the shell on top, then saves the result as a NEW
    /// scene (Rootbound.unity) so SampleScene stays intact as the engine sandbox.
    /// </summary>
    public static class RootboundSceneBuilder
    {
        private const string SampleScenePath  = "Assets/Scenes/SampleScene.unity";
        private const string RootboundScenePath = "Assets/Scenes/Rootbound.unity";
        private const string TestLevelPath    = "Assets/Scripts/Levels/TestLevel01.asset";
        private const string CatalogDir       = "Assets/Levels";
        private const string CatalogPath      = "Assets/Levels/LevelCatalog.asset";

        // Nature palette (mirrors TileSpriteFactory / the approved mockup).
        private static readonly Color SoilBg   = new Color(0.16f, 0.12f, 0.09f, 1f);
        private static readonly Color LeafBg   = new Color(0.13f, 0.22f, 0.16f, 1f);
        private static readonly Color ModalDim = new Color(0.05f, 0.08f, 0.06f, 0.86f);
        private static readonly Color BtnGreen = new Color(0.30f, 0.55f, 0.24f, 1f);
        private static readonly Color BtnBrown = new Color(0.42f, 0.30f, 0.18f, 1f);
        private static readonly Color TextLight = new Color(0.96f, 0.98f, 0.92f, 1f);

        private static TMP_FontAsset _font;

        // ---------------------------------------------------------------------
        // Entry points
        // ---------------------------------------------------------------------

        [MenuItem("Rootbound/Build Full Game Scene", priority = 0)]
        public static void BuildFromMenu()
        {
            bool ok = BuildFullGameScene(out string report);
            if (ok)
                EditorUtility.DisplayDialog("Rootbound", "✅ Built & wired Rootbound.unity.\n\n" +
                    report + "\n\nOpen Assets/Scenes/Rootbound.unity and press Play.", "Great");
            else
                EditorUtility.DisplayDialog("Rootbound", "⚠️ Build reported problems:\n\n" + report, "OK");
        }

        /// <summary>Headless entry (used from -executeMethod). Exits non-zero on failure.</summary>
        public static void BuildHeadless()
        {
            bool ok = false;
            string report = "";
            try { ok = BuildFullGameScene(out report); }
            catch (Exception e) { report = e.ToString(); ok = false; }

            Debug.Log("[RootboundSceneBuilder] " + (ok ? "SUCCESS\n" : "FAILURE\n") + report);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        // ---------------------------------------------------------------------
        // Build
        // ---------------------------------------------------------------------

        public static bool BuildFullGameScene(out string report)
        {
            var log = new System.Text.StringBuilder();

            EnsureTMPEssentials(log);
            EnsureCatalog(log);
            _font = LoadDefaultFont();
            if (_font == null) log.AppendLine("• WARN: no TMP font asset found — menu text may be blank until TMP Essentials import.");

            // Start from the proven engine sandbox and build the shell on top of it.
            var scene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var gridManager = UnityEngine.Object.FindFirstObjectByType<GridManager>();
            var levelController = UnityEngine.Object.FindFirstObjectByType<LevelController>();
            var cam = Camera.main;
            if (gridManager == null || levelController == null || cam == null)
            {
                report = "Could not find GridManager / LevelController / Main Camera in SampleScene.";
                return false;
            }

            RemoveLegacyHud();

            // --- Camera: solid background (not the 3D skybox) + auto-framer. ---
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SoilBg;
            var framer = cam.GetComponent<CameraFramer>();
            if (framer == null) framer = cam.gameObject.AddComponent<CameraFramer>();
            SetRef(framer, "cam", cam);
            SetRef(framer, "gridRoot", gridManager.transform);
            SetFloat(framer, "cellSize", 1f);

            // GridManager taps use this camera explicitly (Awake also falls back to Camera.main).
            SetRef(gridManager, "inputCamera", cam);

            // In the menu flow GameFlow chooses the level after Splash/Menu, so the
            // level must NOT auto-build on Start (that default is for SampleScene).
            SetBool(levelController, "autoStartOnPlay", false);

            // --- Input: UGUI is dead without an EventSystem (+ new Input System module). ---
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // --- Canvases ---
            var screensCanvas = MakeCanvas("ScreensCanvas", 10);
            var overlayCanvas = MakeCanvas("OverlayCanvas", 100);

            // --- Curtain (fade-to-black between levels) on the top-most canvas. ---
            var curtainGo = MakeUIObject("Curtain", overlayCanvas.transform);
            Stretch(curtainGo);
            var curtainImg = curtainGo.AddComponent<Image>();
            curtainImg.color = Color.black;
            curtainGo.AddComponent<CanvasGroup>();
            var curtain = curtainGo.AddComponent<CurtainOverlay>();

            // --- Managers ---
            var managersRoot = new GameObject("[Managers]");
            var saveManager = MakeManager<SaveManager>("SaveManager", managersRoot.transform);
            var screenManager = MakeManager<ScreenManager>("ScreenManager", managersRoot.transform);
            var gameFlow = MakeManager<GameFlow>("GameFlow", managersRoot.transform);
            var connectivity = MakeManager<ConnectivityService>("ConnectivityService", managersRoot.transform);

            // --- Screens (order matters: modals last so they draw/​raycast on top) ---
            var splash = BuildSplash(screensCanvas.transform);
            var mainMenu = BuildMainMenu(screensCanvas.transform, gameFlow, saveManager);
            var levelSelect = BuildLevelSelect(screensCanvas.transform, gameFlow, saveManager);
            var hud = BuildGameplayHud(screensCanvas.transform, gameFlow, levelController);
            var outOfLives = BuildOutOfLives(screensCanvas.transform, gameFlow, saveManager, connectivity);
            var win = BuildWin(screensCanvas.transform, gameFlow);
            var lose = BuildLose(screensCanvas.transform, gameFlow);

            // --- Wire the managers ---
            // Load the catalog HERE, immediately before wiring. OpenScene(Single) and
            // other AssetDatabase activity can unload a ScriptableObject loaded earlier,
            // leaving the catalog fields at fileID:0 — loading it last-moment avoids that.
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            log.AppendLine($"• catalog at wire time: null={catalog == null}, levels={(catalog != null ? catalog.TotalLevels : -1)}");
            SetRef(saveManager, "catalog", catalog);

            SetRef(gameFlow, "screenManager", screenManager);
            SetRef(gameFlow, "levelController", levelController);
            SetRef(gameFlow, "gridManager", gridManager);
            SetRef(gameFlow, "cameraFramer", framer);
            SetRef(gameFlow, "catalog", catalog);
            SetRef(gameFlow, "saveManager", saveManager);
            SetRef(gameFlow, "curtain", curtain);
            SetInt(gameFlow, "coinsPerWin", 20);
            SetFloat(gameFlow, "splashSeconds", 2.5f);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, RootboundScenePath);
            if (!saved) { report = "Failed to save scene to " + RootboundScenePath; return false; }

            SetBuildScene(RootboundScenePath);

            // Verify in-memory (references intact), THEN persist. A Refresh here
            // would re-import assets and could stale the just-wired asset refs.
            bool verified = VerifyScene(log);
            AssetDatabase.SaveAssets();

            log.Insert(0, $"Scene: {RootboundScenePath}\nCatalog levels: {(catalog != null ? catalog.TotalLevels : 0)}\n" +
                          $"Screens wired: 7\nVerification: {(verified ? "PASS" : "FAIL")}\n\n");
            report = log.ToString();
            return verified;
        }

        // ---------------------------------------------------------------------
        // Screen builders
        // ---------------------------------------------------------------------

        private static SplashScreen BuildSplash(Transform parent)
        {
            var (root, content) = MakeScreen("Splash_Screen", parent, ScreenId.Splash, LeafBg);
            var s = root.AddComponent<SplashScreen>();
            SetEnum(s, "id", (int)ScreenId.Splash);
            MakeText("Title", content, "ROOTBOUND", 96, TextAlignmentOptions.Center,
                     new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(900, 200));
            MakeText("Sub", content, "tap to grow", 40, TextAlignmentOptions.Center,
                     new Vector2(0.5f, 0.5f), new Vector2(0, -140), new Vector2(700, 90));
            return s;
        }

        private static MainMenuScreen BuildMainMenu(Transform parent, GameFlow gf, SaveManager sm)
        {
            var (root, content) = MakeScreen("MainMenu_Screen", parent, ScreenId.MainMenu, LeafBg);
            var s = root.AddComponent<MainMenuScreen>();
            SetEnum(s, "id", (int)ScreenId.MainMenu);

            MakeText("Title", content, "ROOTBOUND", 88, TextAlignmentOptions.Center,
                     new Vector2(0.5f, 1f), new Vector2(0, -320), new Vector2(900, 180));
            var coins = MakeText("Coins", content, "0", 44, TextAlignmentOptions.Right,
                     new Vector2(1f, 1f), new Vector2(-60, -60), new Vector2(300, 80));
            var play = MakeButton("PlayButton", content, "PLAY", BtnGreen,
                     new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(460, 150));

            SetRef(s, "gameFlow", gf);
            SetRef(s, "saveManager", sm);
            SetRef(s, "playButton", play);
            SetRef(s, "coinsText", coins);
            return s;
        }

        private static LevelSelectScreen BuildLevelSelect(Transform parent, GameFlow gf, SaveManager sm)
        {
            var (root, content) = MakeScreen("LevelSelect_Screen", parent, ScreenId.LevelSelect, SoilBg);
            var s = root.AddComponent<LevelSelectScreen>();
            SetEnum(s, "id", (int)ScreenId.LevelSelect);

            MakeText("Title", content, "SELECT LEVEL", 64, TextAlignmentOptions.Center,
                     new Vector2(0.5f, 1f), new Vector2(0, -260), new Vector2(900, 140));

            var buttons = new Button[3];
            for (int i = 0; i < 3; i++)
                buttons[i] = MakeButton($"Level{i + 1}", content, (i + 1).ToString(), BtnGreen,
                     new Vector2(0.5f, 0.5f), new Vector2(0, 240 - i * 220), new Vector2(360, 180));

            var back = MakeButton("BackButton", content, "BACK", BtnBrown,
                     new Vector2(0.5f, 0f), new Vector2(0, 200), new Vector2(320, 120));

            SetRef(s, "gameFlow", gf);
            SetRef(s, "saveManager", sm);
            SetRef(s, "backButton", back);
            SetRefArray(s, "levelButtons", buttons);
            return s;
        }

        private static GameplayHudScreen BuildGameplayHud(Transform parent, GameFlow gf, LevelController lc)
        {
            // Transparent root — the world-space grid must show through the HUD.
            var (root, content) = MakeScreen("GameplayHud_Screen", parent, ScreenId.GameplayHud, Color.clear, transparent: true);
            var s = root.AddComponent<GameplayHudScreen>();
            SetEnum(s, "id", (int)ScreenId.GameplayHud);

            var moves = MakeText("MovesText", content, "25", 64, TextAlignmentOptions.Left,
                     new Vector2(0f, 1f), new Vector2(70, -70), new Vector2(300, 100), raycast: false);
            var levelLabel = MakeText("LevelLabel", content, "LEVEL 1", 52, TextAlignmentOptions.Center,
                     new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(500, 100), raycast: false);
            var goal = MakeText("GoalText", content, "0/1", 56, TextAlignmentOptions.Right,
                     new Vector2(1f, 1f), new Vector2(-70, -70), new Vector2(300, 100), raycast: false);
            var back = MakeButton("MenuButton", content, "≡", BtnBrown,
                     new Vector2(0f, 1f), new Vector2(70, -180), new Vector2(120, 100));

            SetRef(s, "gameFlow", gf);
            SetRef(s, "levelController", lc);
            SetRef(s, "movesText", moves);
            SetRef(s, "levelLabel", levelLabel);
            SetRef(s, "goalText", goal);
            SetRef(s, "backButton", back);
            return s;
        }

        private static WinScreen BuildWin(Transform parent, GameFlow gf)
        {
            var (root, content) = MakeScreen("Win_Screen", parent, ScreenId.Win, ModalDim);
            var s = root.AddComponent<WinScreen>();
            SetEnum(s, "id", (int)ScreenId.Win);

            var title = MakeText("Title", content, "Level Complete!", 72, TextAlignmentOptions.Center,
                     new Vector2(0.5f, 0.5f), new Vector2(0, 320), new Vector2(900, 160));
            var stars = MakeText("Stars", content, "★★★", 80, TextAlignmentOptions.Center,
                     new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(700, 140));
            var next = MakeButton("NextButton", content, "NEXT", BtnGreen,
                     new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(460, 140));
            var replay = MakeButton("ReplayButton", content, "REPLAY", BtnBrown,
                     new Vector2(0.5f, 0.5f), new Vector2(0, -230), new Vector2(460, 130));
            var menu = MakeButton("MenuButton", content, "MENU", BtnBrown,
                     new Vector2(0.5f, 0.5f), new Vector2(0, -390), new Vector2(460, 130));

            SetRef(s, "gameFlow", gf);
            SetRef(s, "titleText", title);
            SetRef(s, "starsText", stars);
            SetRef(s, "nextButton", next);
            SetRef(s, "replayButton", replay);
            SetRef(s, "menuButton", menu);
            return s;
        }

        private static LoseScreen BuildLose(Transform parent, GameFlow gf)
        {
            var (root, content) = MakeScreen("Lose_Screen", parent, ScreenId.Lose, ModalDim);
            var s = root.AddComponent<LoseScreen>();
            SetEnum(s, "id", (int)ScreenId.Lose);

            MakeText("Title", content, "Out of Moves", 72, TextAlignmentOptions.Center,
                     new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(900, 160));
            var retry = MakeButton("RetryButton", content, "RETRY", BtnGreen,
                     new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(460, 140));
            var menu = MakeButton("MenuButton", content, "MENU", BtnBrown,
                     new Vector2(0.5f, 0.5f), new Vector2(0, -160), new Vector2(460, 130));

            SetRef(s, "gameFlow", gf);
            SetRef(s, "retryButton", retry);
            SetRef(s, "menuButton", menu);
            return s;
        }

        private static OutOfLivesScreen BuildOutOfLives(Transform parent, GameFlow gf, SaveManager sm, ConnectivityService cs)
        {
            var (root, content) = MakeScreen("OutOfLives_Screen", parent, ScreenId.OutOfLives, ModalDim);
            var s = root.AddComponent<OutOfLivesScreen>();
            SetEnum(s, "id", (int)ScreenId.OutOfLives);

            MakeText("Title", content, "Out of Lives", 72, TextAlignmentOptions.Center,
                     new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(900, 160));
            var timer = MakeText("Timer", content, "00:00", 60, TextAlignmentOptions.Center,
                     new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(700, 130));
            var watchAd = MakeButton("WatchAdButton", content, "WATCH AD (+1)", BtnGreen,
                     new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(560, 140));
            var wait = MakeButton("WaitButton", content, "WAIT", BtnBrown,
                     new Vector2(0.5f, 0.5f), new Vector2(0, -210), new Vector2(460, 130));
            var menu = MakeButton("MenuButton", content, "MENU", BtnBrown,
                     new Vector2(0.5f, 0.5f), new Vector2(0, -360), new Vector2(460, 130));

            SetRef(s, "gameFlow", gf);
            SetRef(s, "saveManager", sm);
            SetRef(s, "connectivity", cs);
            SetRef(s, "timerText", timer);
            SetRef(s, "waitButton", wait);
            SetRef(s, "watchAdButton", watchAd);
            SetRef(s, "menuButton", menu);
            return s;
        }

        // ---------------------------------------------------------------------
        // UI construction helpers
        // ---------------------------------------------------------------------

        /// <summary>Screen root (full-screen panel + CanvasGroup) with an inner safe-area Content child.</summary>
        private static (GameObject root, Transform content) MakeScreen(
            string name, Transform parent, ScreenId id, Color bg, bool transparent = false)
        {
            var root = MakeUIObject(name, parent);
            Stretch(root);
            if (!transparent)
            {
                var img = root.AddComponent<Image>();
                img.color = bg;                 // opaque panel / modal dim + raycast blocker
                img.raycastTarget = true;
            }
            root.AddComponent<CanvasGroup>();

            var content = MakeUIObject("Content", root.transform);
            Stretch(content);
            content.AddComponent<SafeAreaFitter>();
            return (root, content.transform);
        }

        private static Canvas MakeCanvas(string name, int sortOrder)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f; // match width (portrait)
            return canvas;
        }

        private static T MakeManager<T>(string name, Transform parent) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        private static GameObject MakeUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Stretch(GameObject go)
        {
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
        }

        private static TMP_Text MakeText(string name, Transform parent, string text, float size,
            TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 sizeDelta, bool raycast = true)
        {
            var go = MakeUIObject(name, parent);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = TextLight;
            tmp.raycastTarget = raycast;
            if (_font != null) tmp.font = _font;
            return tmp;
        }

        private static Button MakeButton(string name, Transform parent, string label, Color color,
            Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = MakeUIObject(name, parent);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = color;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var lbl = MakeText("Label", go.transform, label, size.y * 0.42f, TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), Vector2.zero, size, raycast: false);
            Stretch(lbl.gameObject);
            return btn;
        }

        private static void RemoveLegacyHud()
        {
            // GameplayHudScreen replaces the old HudController/HUDCanvas from the M0 sandbox.
            var hud = UnityEngine.Object.FindFirstObjectByType<HudController>();
            if (hud != null) UnityEngine.Object.DestroyImmediate(hud.gameObject);

            var canvasGo = GameObject.Find("HUDCanvas");
            if (canvasGo != null) UnityEngine.Object.DestroyImmediate(canvasGo);
        }

        // ---------------------------------------------------------------------
        // Prerequisites: TMP essentials + level catalog
        // ---------------------------------------------------------------------

        private static void EnsureTMPEssentials(System.Text.StringBuilder log)
        {
            if (Directory.Exists("Assets/TextMesh Pro"))
            {
                log.AppendLine("• TMP Essentials already present.");
                return;
            }

            try
            {
                // Interactive/editor path. Internally this calls the async
                // AssetDatabase.ImportPackage, so in batch mode the essentials are
                // pre-extracted to disk BEFORE this run (see build script) — this
                // branch then no-ops because the folder already exists above.
                TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh();
                log.AppendLine("• Requested TMP Essentials import (may finish asynchronously).");
            }
            catch (Exception e) { log.AppendLine("• TMP import failed: " + e.Message); }
        }

        private static TMP_FontAsset LoadDefaultFont()
        {
            // Prefer the standard LiberationSans SDF that ships with TMP Essentials.
            var direct = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (direct != null) return direct;

            foreach (var guid in AssetDatabase.FindAssets("t:TMP_FontAsset"))
            {
                var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (fa != null) return fa;
            }
            return null;
        }

        private static LevelCatalog EnsureCatalog(System.Text.StringBuilder log)
        {
            var existing = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (existing != null && existing.TotalLevels > 0)
            {
                log.AppendLine($"• LevelCatalog already exists ({existing.TotalLevels} levels).");
                return existing;
            }

            var testLevel = AssetDatabase.LoadAssetAtPath<LevelData>(TestLevelPath);
            if (testLevel == null)
            {
                log.AppendLine("• ERROR: TestLevel01 missing — catalog will be empty.");
                return existing;
            }

            if (!AssetDatabase.IsValidFolder(CatalogDir))
                AssetDatabase.CreateFolder("Assets", "Levels");

            var catalog = existing != null ? existing : ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.worlds = new[]
            {
                new LevelCatalog.World
                {
                    displayName = "Tiny Seed",
                    levels = new[] { testLevel, testLevel, testLevel }
                }
            };

            if (existing == null) AssetDatabase.CreateAsset(catalog, CatalogPath);
            else EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            log.AppendLine($"• Created LevelCatalog at {CatalogPath} (3× TestLevel01).");
            return catalog;
        }

        // ---------------------------------------------------------------------
        // Build settings + verification
        // ---------------------------------------------------------------------

        private static void SetBuildScene(string path)
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        }

        /// <summary>
        /// Static wiring audit: catches the real runtime risk — an unassigned
        /// [SerializeField] that would null-ref at Play. Loads the saved scene and
        /// asserts every screen exists with a unique Id and no critical null refs.
        /// </summary>
        private static bool VerifyScene(System.Text.StringBuilder log)
        {
            bool ok = true;

            var screens = UnityEngine.Object.FindObjectsByType<UIScreen>(FindObjectsSortMode.None);
            var ids = new HashSet<ScreenId>();
            foreach (var s in screens) ids.Add(s.Id);
            var required = (ScreenId[])Enum.GetValues(typeof(ScreenId));
            foreach (var id in required)
                if (!ids.Contains(id)) { log.AppendLine($"• MISSING screen: {id}"); ok = false; }
            if (screens.Length != required.Length)
                log.AppendLine($"• NOTE: {screens.Length} screens found, {required.Length} ScreenIds.");

            var gf = UnityEngine.Object.FindFirstObjectByType<GameFlow>();
            ok &= RequireRefs(gf, log, "screenManager", "levelController", "gridManager",
                                       "cameraFramer", "catalog", "saveManager", "curtain");

            var sm = UnityEngine.Object.FindFirstObjectByType<SaveManager>();
            ok &= RequireRefs(sm, log, "catalog");

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            { log.AppendLine("• MISSING EventSystem"); ok = false; }

            return ok;
        }

        private static bool RequireRefs(Component c, System.Text.StringBuilder log, params string[] fields)
        {
            if (c == null) { log.AppendLine("• MISSING component for refs: " + string.Join(",", fields)); return false; }
            bool ok = true;
            var so = new SerializedObject(c);
            foreach (var f in fields)
            {
                var p = so.FindProperty(f);
                if (p == null || p.objectReferenceValue == null)
                { log.AppendLine($"• UNWIRED {c.GetType().Name}.{f}"); ok = false; }
            }
            return ok;
        }

        // ---------------------------------------------------------------------
        // SerializedObject setters (wire private [SerializeField]s from the editor)
        // ---------------------------------------------------------------------

        private static void SetRef(Component c, string field, UnityEngine.Object value)
        {
            var so = new SerializedObject(c);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Builder] {c.GetType().Name} has no field '{field}'"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetRefArray(Component c, string field, UnityEngine.Object[] values)
        {
            var so = new SerializedObject(c);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Builder] {c.GetType().Name} has no array '{field}'"); return; }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(Component c, string field, bool value) => SetProp(c, field, p => p.boolValue = value);
        private static void SetInt(Component c, string field, int value) => SetProp(c, field, p => p.intValue = value);
        private static void SetFloat(Component c, string field, float value) => SetProp(c, field, p => p.floatValue = value);
        private static void SetEnum(Component c, string field, int value) => SetProp(c, field, p => p.enumValueIndex = value);

        private static void SetProp(Component c, string field, Action<SerializedProperty> apply)
        {
            var so = new SerializedObject(c);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogWarning($"[Builder] {c.GetType().Name} has no field '{field}'"); return; }
            apply(p);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

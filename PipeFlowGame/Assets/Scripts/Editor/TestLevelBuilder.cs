using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using PipeFlow.Core;
using PipeFlow.Levels;
using PipeFlow.UI;

namespace PipeFlow.EditorTools
{
    /// <summary>
    /// One-shot editor tooling to generate the first playable test level
    /// asset and wire a scene to it. Run via menu once; afterward the level
    /// asset and scene are ordinary checked-in content, not code-generated
    /// at runtime (level content must be data, per project convention).
    /// </summary>
    public static class TestLevelBuilder
    {
        private const string LevelAssetPath = "Assets/Scripts/Levels/TestLevel01.asset";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("PipeFlow/Build Test Level Asset")]
        public static void BuildTestLevelAsset()
        {
            var level = ScriptableObject.CreateInstance<LevelData>();
            level.width = 7;
            level.height = 8;
            level.moveLimit = 25;

            var defs = new TileDefinition[level.width * level.height];
            for (int i = 0; i < defs.Length; i++)
                defs[i] = new TileDefinition { kind = TileKind.Blocked, openSides = PipeDir.None };

            void Set(int x, int y, TileKind kind, PipeDir dir)
            {
                defs[y * level.width + x] = new TileDefinition { kind = kind, openSides = dir };
            }

            // Row 0 is the bottom of the grid (matches world +Y upward). Path:
            // straight down column 0, elbow turn at (0,3)/(1,3), straight
            // down column 1 to the goal. Path tiles are authored 1-3 steps
            // clockwise off their solved orientation (brute-force verified
            // solvable in 13 of the 25 allotted moves) — don't hand-edit
            // these masks without re-verifying solvability.
            Set(0, 7, TileKind.Source, PipeDir.All);
            Set(0, 6, TileKind.Straight, PipeDir.E | PipeDir.W);   // solved: N|S (rotate x1)
            Set(0, 5, TileKind.Straight, PipeDir.N | PipeDir.S);   // solved: N|S (rotate x2)
            Set(0, 4, TileKind.Straight, PipeDir.E | PipeDir.W);   // solved: N|S (rotate x3)
            Set(0, 3, TileKind.Elbow, PipeDir.N | PipeDir.W);      // solved: N|E (rotate x1)
            Set(1, 3, TileKind.Elbow, PipeDir.N | PipeDir.E);      // solved: S|W (rotate x2)
            Set(1, 2, TileKind.Straight, PipeDir.E | PipeDir.W);   // solved: N|S (rotate x3)
            Set(1, 1, TileKind.Straight, PipeDir.E | PipeDir.W);   // solved: N|S (rotate x1)
            Set(1, 0, TileKind.Goal, PipeDir.None);

            // Extra unused pipe pieces scattered as distractors, matching the
            // reference image's grid full of tiles where most aren't on the solution path.
            Set(2, 6, TileKind.Elbow, PipeDir.N | PipeDir.E);
            Set(4, 6, TileKind.Elbow, PipeDir.N | PipeDir.W);
            Set(5, 5, TileKind.Tee, PipeDir.N | PipeDir.E | PipeDir.W);
            Set(2, 4, TileKind.Elbow, PipeDir.E | PipeDir.S);
            Set(4, 2, TileKind.Cross, PipeDir.All);
            Set(5, 1, TileKind.Elbow, PipeDir.S | PipeDir.W);
            Set(3, 0, TileKind.Straight, PipeDir.E | PipeDir.W);

            level.tiles = defs;

            AssetDatabase.CreateAsset(level, LevelAssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"PipeFlow: created test level asset at {LevelAssetPath}");
        }

        [MenuItem("PipeFlow/Wire Sample Scene To Test Level")]
        public static void WireSampleScene()
        {
            // Load the level asset AFTER opening the scene: OpenScene(Single) unloads
            // the previous scene context and can invalidate an asset reference that
            // was loaded beforehand, throwing MissingReferenceException on first use.
            var scene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var level = AssetDatabase.LoadAssetAtPath<LevelData>(LevelAssetPath);
            if (level == null)
            {
                Debug.LogError("PipeFlow: build the test level asset first (PipeFlow > Build Test Level Asset).");
                return;
            }

            // Camera
            var cameraGo = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera", typeof(Camera));
            var cam = cameraGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.tag = "MainCamera";
            cam.backgroundColor = new Color(0.10f, 0.20f, 0.18f);
            cameraGo.transform.position = new Vector3(3f, 3.5f, -10f);

            // Grid root
            var gridRootGo = GameObject.Find("GridRoot") ?? new GameObject("GridRoot");
            gridRootGo.transform.position = new Vector3(-3f, -3.5f, 0f);
            var gridManager = gridRootGo.GetComponent<GridManager>() ?? gridRootGo.AddComponent<GridManager>();

            // Level controller root
            var levelGo = GameObject.Find("LevelController") ?? new GameObject("LevelController");
            var levelController = levelGo.GetComponent<LevelController>() ?? levelGo.AddComponent<LevelController>();

            var so = new SerializedObject(levelController);
            so.FindProperty("gridManager").objectReferenceValue = gridManager;
            so.FindProperty("levelData").objectReferenceValue = level;
            so.ApplyModifiedProperties();

            BuildHud(levelController);

            EditorUtility.SetDirty(gridRootGo);
            EditorUtility.SetDirty(levelGo);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log($"PipeFlow: sample scene wired and saved to {SampleScenePath}. Press Play to test.");
        }

        private static void BuildHud(LevelController levelController)
        {
            var canvasGo = GameObject.Find("HUDCanvas");
            Canvas canvas;
            if (canvasGo == null)
            {
                canvasGo = new GameObject("HUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 1920);
            }
            else
            {
                canvas = canvasGo.GetComponent<Canvas>();
            }

            var movesText = FindOrCreateText(canvas.transform, "MovesText", new Vector2(0f, 1f), new Vector2(150, -80), 64);
            var winPanel = FindOrCreatePanel(canvas.transform, "WinPanel", "You Win!", new Color(0.15f, 0.5f, 0.2f, 0.9f));
            var losePanel = FindOrCreatePanel(canvas.transform, "LosePanel", "Out of Moves", new Color(0.5f, 0.15f, 0.15f, 0.9f));

            var hudGo = GameObject.Find("HudController") ?? new GameObject("HudController");
            var hud = hudGo.GetComponent<HudController>() ?? hudGo.AddComponent<HudController>();

            var so = new SerializedObject(hud);
            so.FindProperty("levelController").objectReferenceValue = levelController;
            so.FindProperty("movesText").objectReferenceValue = movesText;
            so.FindProperty("winPanel").objectReferenceValue = winPanel;
            so.FindProperty("losePanel").objectReferenceValue = losePanel;
            so.ApplyModifiedProperties();
        }

        private static Text FindOrCreateText(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos, int fontSize)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(Text));
            go.transform.SetParent(parent, false);

            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = "25";

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(200, 100);

            return text;
        }

        private static GameObject FindOrCreatePanel(Transform parent, string name, string message, Color bg)
        {
            var existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);

            var image = go.GetComponent<Image>();
            image.color = bg;

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var labelTransform = go.transform.Find("Label");
            GameObject labelGo = labelTransform != null ? labelTransform.gameObject : new GameObject("Label", typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            var label = labelGo.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 72;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.text = message;
            var labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            go.SetActive(false);
            return go;
        }
    }
}

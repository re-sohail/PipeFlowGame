using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using PipeFlow.Levels;

namespace PipeFlow.Core
{
    /// <summary>
    /// Builds and holds the tile grid from LevelData, listens for tap input
    /// to rotate tiles, and re-runs FlowSolver after every move to update
    /// which tiles are wet. Project uses the new Input System exclusively
    /// (Player Settings > Active Input Handling), so tile taps are read via
    /// Mouse/Touchscreen + a Physics2D raycast rather than OnMouseDown.
    /// </summary>
    public class GridManager : MonoBehaviour
    {
        [SerializeField] private float cellSize = 1f;
        [SerializeField] private Camera inputCamera;

        private PipeTile[,] grid;
        private PipeTile source;
        private PipeTile goal;
        private LevelData levelData;

        /// <summary>Fired after a player-triggered rotation + flow recalculation with whether the goal is currently wet.</summary>
        public event Action<bool> FlowRecalculated;

        /// <summary>Fired once after the initial grid build, before any moves are spent.</summary>
        public event Action<bool> InitialFlowCalculated;

        public int Width => levelData.width;
        public int Height => levelData.height;

        private void Awake()
        {
            if (inputCamera == null) inputCamera = Camera.main;
        }

        public void BuildGrid(LevelData data)
        {
            // Always start from a clean slate: replay/next-level call BuildGrid
            // again, and without this the runtime-created tiles would stack.
            ClearGrid();

            levelData = data;
            grid = new PipeTile[data.width, data.height];

            for (int y = 0; y < data.height; y++)
            {
                for (int x = 0; x < data.width; x++)
                {
                    var def = data.GetTile(x, y);
                    var tile = CreateTile(x, y, def);
                    grid[x, y] = tile;

                    if (tile.IsSource) source = tile;
                    if (tile.IsGoal) goal = tile;
                }
            }

            RecalculateFlow(isInitial: true);
        }

        /// <summary>
        /// Destroys all tiles from a previous level and clears cached references.
        /// Safe to call when no grid exists. Tiles are children of this transform,
        /// so we also sweep any stray children left by a partial build.
        /// </summary>
        public void ClearGrid()
        {
            if (grid != null)
            {
                foreach (var tile in grid)
                    if (tile != null) Destroy(tile.gameObject);
                grid = null;
            }

            for (int i = transform.childCount - 1; i >= 0; i--)
                Destroy(transform.GetChild(i).gameObject);

            source = null;
            goal = null;
        }

        private PipeTile CreateTile(int x, int y, TileDefinition def)
        {
            var go = new GameObject($"Tile_{x}_{y}");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(x * cellSize, y * cellSize, 0f);

            var tile = go.AddComponent<PipeTile>();
            bool isSource = def.kind == TileKind.Source;
            bool isGoal = def.kind == TileKind.Goal;
            bool isBlocked = def.kind == TileKind.Blocked;
            tile.Initialize(x, y, def.openSides, isSource, isGoal, isBlocked);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 0;

            if (tile.IsRotatable)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.size = Vector2.one * cellSize * 0.95f;
            }

            var visual = go.AddComponent<TileVisual>();
            // Deterministic pseudo-variety for blocker art: alternate rock/bush by grid position.
            bool bushBlocker = isBlocked && ((x + y) % 2 == 0);
            visual.Initialize(bushBlocker);

            return tile;
        }

        private void Update()
        {
            Vector2? tapScreenPos = ReadTapThisFrame();
            if (tapScreenPos == null) return;

            // Ignore taps that land on UI (HUD cards, power-up bar, or any modal
            // panel): those must not rotate tiles sitting behind them. Guarded for
            // a missing EventSystem so this is safe before one is added to the scene.
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            if (eventSystem != null && eventSystem.IsPointerOverGameObject()) return;

            var tile = RaycastTile(tapScreenPos.Value);
            if (tile == null) return;

            TryRotateTile(tile);
        }

        /// <summary>Rotates the given tile and recalculates flow if it belongs to this grid. Returns whether the rotation happened.</summary>
        public bool TryRotateTile(PipeTile tile)
        {
            if (tile == null || !tile.IsRotatable) return false;
            if (!tile.TryRotateClockwise()) return false;

            RecalculateFlow(isInitial: false);
            return true;
        }

        private Vector2? ReadTapThisFrame()
        {
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                return Mouse.current.position.ReadValue();

            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                return Touchscreen.current.primaryTouch.position.ReadValue();

            return null;
        }

        private PipeTile RaycastTile(Vector2 screenPos)
        {
            if (inputCamera == null) return null;

            Vector2 worldPos = inputCamera.ScreenToWorldPoint(screenPos);
            var hit = Physics2D.OverlapPoint(worldPos);
            return hit != null ? hit.GetComponent<PipeTile>() : null;
        }

        private void RecalculateFlow(bool isInitial)
        {
            var wetTiles = FlowSolver.Solve(grid, source);

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    var tile = grid[x, y];
                    bool wet = wetTiles.Contains(tile);
                    tile.SetFilled(wet);
                    tile.GetComponent<TileVisual>().Refresh(wet);
                }
            }

            bool goalReached = goal != null && wetTiles.Contains(goal);

            if (isInitial) InitialFlowCalculated?.Invoke(goalReached);
            else FlowRecalculated?.Invoke(goalReached);
        }
    }
}

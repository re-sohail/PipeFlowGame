using UnityEngine;

namespace PipeFlow.Core
{
    /// <summary>
    /// Frames the orthographic camera so any N×M grid fits the screen width with
    /// bands reserved at the top (HUD cards) and bottom (power-up bar). Recomputes
    /// on resolution/orientation changes so the grid stays fully visible across all
    /// portrait aspect ratios. Tiles are world-space sprites laid out from GridRoot
    /// at (x·cellSize, y·cellSize), matching GridManager.
    /// </summary>
    public class CameraFramer : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private Transform gridRoot;
        [SerializeField] private float cellSize = 1f;

        [Header("Screen fractions reserved for HUD (0..1)")]
        [SerializeField, Range(0f, 0.5f)] private float topBand = 0.27f;
        [SerializeField, Range(0f, 0.5f)] private float bottomBand = 0.12f;

        [Tooltip("Extra world-space padding around the grid, in cells.")]
        [SerializeField] private float marginCells = 0.5f;

        private int gridW, gridH;
        private int lastScreenW, lastScreenH;

        private void Awake()
        {
            if (cam == null) cam = Camera.main;
        }

        /// <summary>Call once per level build with the grid's dimensions.</summary>
        public void Frame(int width, int height)
        {
            gridW = width;
            gridH = height;
            Recompute();
        }

        private void Update()
        {
            if (Screen.width != lastScreenW || Screen.height != lastScreenH)
                Recompute();
        }

        private void Recompute()
        {
            if (cam == null || gridW <= 0 || gridH <= 0) return;

            lastScreenW = Screen.width;
            lastScreenH = Screen.height;

            float playable = Mathf.Clamp(1f - topBand - bottomBand, 0.1f, 1f);
            float margin = marginCells * cellSize;

            Vector3 origin = gridRoot != null ? gridRoot.position : Vector3.zero;
            float gridCenterX = origin.x + (gridW - 1) * cellSize * 0.5f;
            float gridCenterY = origin.y + (gridH - 1) * cellSize * 0.5f;

            // Half-extents the grid needs, including margin.
            float halfW = gridW * cellSize * 0.5f + margin;
            float halfH = gridH * cellSize * 0.5f + margin;

            // orthographicSize is half the view height in world units.
            float sizeForWidth = halfW / Mathf.Max(0.0001f, cam.aspect);
            float sizeForHeight = halfH / playable;
            float orthoSize = Mathf.Max(sizeForWidth, sizeForHeight);
            cam.orthographicSize = orthoSize;

            // Shift the camera up so the grid centers within the playable band
            // (between the top HUD band and the bottom power-up band).
            float bandOffsetY = orthoSize * (topBand - bottomBand);
            cam.transform.position = new Vector3(
                gridCenterX,
                gridCenterY + bandOffsetY,
                cam.transform.position.z);
        }
    }
}

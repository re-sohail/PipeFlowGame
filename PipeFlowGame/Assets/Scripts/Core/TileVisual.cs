using UnityEngine;

namespace PipeFlow.Core
{
    /// <summary>
    /// Renders a PipeTile using procedurally generated sprites and keeps the
    /// visual in sync via the tile's Rotated event, plus explicit refresh
    /// calls from GridManager whenever flow is recalculated (rotation alone
    /// doesn't tell a tile whether it just became wet or dry).
    /// </summary>
    [RequireComponent(typeof(PipeTile))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class TileVisual : MonoBehaviour
    {
        private PipeTile tile;
        private SpriteRenderer spriteRenderer;
        private bool isBushBlocker;

        public void Initialize(bool bushBlocker)
        {
            isBushBlocker = bushBlocker;
            tile = GetComponent<PipeTile>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            tile.Rotated += OnRotated;
            Refresh(false);
        }

        private void OnDestroy()
        {
            if (tile != null) tile.Rotated -= OnRotated;
        }

        private void OnRotated(PipeTile _)
        {
            Refresh(tile.IsFilled);
        }

        /// <summary>Redraws this tile's sprite for its current shape and wet state.</summary>
        public void Refresh(bool wet)
        {
            if (tile.IsSource)
            {
                spriteRenderer.sprite = TileSpriteFactory.GetSourceSprite();
            }
            else if (tile.IsGoal)
            {
                spriteRenderer.sprite = TileSpriteFactory.GetGoalSprite(wet);
            }
            else if (tile.IsBlocked)
            {
                spriteRenderer.sprite = TileSpriteFactory.GetBlockedSprite(isBushBlocker);
            }
            else
            {
                spriteRenderer.sprite = TileSpriteFactory.GetPipeSprite(tile.OpenSides, wet);
            }
        }
    }
}

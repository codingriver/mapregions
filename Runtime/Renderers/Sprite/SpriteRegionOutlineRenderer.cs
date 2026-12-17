using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodingRiver.MapRegions
{
    [DisallowMultipleComponent]
    public sealed class SpriteRegionOutlineRenderer : MonoBehaviour
    {
        [SerializeField] private Sprite line;
        [SerializeField] private Sprite outerCorner;
        [SerializeField] private Sprite innerCorner;
        [SerializeField] private Vector2 cellSize = Vector2.one;
        [SerializeField, Min(0.001f)] private float width = 0.2f;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private int sortingOrder;

        private readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();

        public void SetSprites(Sprite lineSprite, Sprite outerSprite, Sprite innerSprite)
        {
            line = lineSprite;
            outerCorner = outerSprite;
            innerCorner = innerSprite;
        }

        public void SetStyle(Vector2 gridCellSize, float lineWidth, Color tint, int order = 0)
        {
            if (!(gridCellSize.x > 0) || !(gridCellSize.y > 0) || !(lineWidth > 0))
                throw new ArgumentOutOfRangeException(nameof(lineWidth));
            cellSize = gridCellSize;
            width = lineWidth;
            color = tint;
            sortingOrder = order;
        }

        /// <summary>Accepts orthogonal contours and draws on the local XZ plane.</summary>
        public void SetContours(IEnumerable<GridContour> contours)
        {
            if (contours == null) throw new ArgumentNullException(nameof(contours));
            if (line == null) throw new InvalidOperationException("Set line and corner sprites before drawing.");

            int used = 0;
            foreach (var contour in contours)
            {
                var points = contour.Points;
                for (int i = 0; i < points.Count; i++)
                {
                    var current = Vector2.Scale(points[i], cellSize);
                    var previous = Vector2.Scale(points[(i + points.Count - 1) % points.Count], cellSize);
                    var next = Vector2.Scale(points[(i + 1) % points.Count], cellSize);
                    var direction = next - current;
                    float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

                    var following = Vector2.Scale(points[(i + 2) % points.Count], cellSize);
                    float start = CornerTrim(current - previous, direction, out var corner, out bool outer);
                    float end = CornerTrim(direction, following - next, out _, out _);
                    float length = direction.magnitude - start - end;
                    if (length > 0f)
                    {
                        var center = (current + next + direction.normalized * (start - end)) * 0.5f;
                        Draw(used++, line, center, angle, length, width);
                    }

                    if (start > 0f)
                    {
                        // Both sprites have arms pointing left and down. The outer
                        // sprite is centred, the inner sprite pivots at top right.
                        float size = outer ? 2f * start : start;
                        Draw(used++, corner, current, angle + (outer ? 180f : 90f), size, size);
                    }
                }
            }
            HideFrom(used);
        }

        private float CornerTrim(Vector2 incoming, Vector2 outgoing, out Sprite sprite, out bool outer)
        {
            float turn = incoming.x * outgoing.y - incoming.y * outgoing.x;
            outer = turn > 0f;
            sprite = outer ? outerCorner : innerCorner;
            if (sprite == null || turn == 0f) return 0f;
            // Reserve the same length on both adjoining segments, including short edges.
            return Mathf.Min(width, 0.5f * Mathf.Min(incoming.magnitude, outgoing.magnitude));
        }

        public void Clear() => HideFrom(0);

        private void Draw(int index, Sprite sprite, Vector2 position, float angle, float length, float height)
        {
            SpriteRenderer piece;
            if (index == pool.Count)
            {
                var item = new GameObject("Border sprite") { hideFlags = HideFlags.DontSave };
                item.transform.SetParent(transform, false);
                piece = item.AddComponent<SpriteRenderer>();
                pool.Add(piece);
            }
            else piece = pool[index];

            piece.sprite = sprite;
            piece.color = color;
            piece.sortingOrder = sortingOrder;
            var pieceTransform = piece.transform;
            pieceTransform.localPosition = new Vector3(position.x, 0, position.y);
            pieceTransform.localRotation = Quaternion.Euler(90, 0, 0) * Quaternion.Euler(0, 0, angle);
            // Tight sprite meshes may omit transparent padding. Scale the full source rect.
            var size = sprite.rect.size / sprite.pixelsPerUnit;
            pieceTransform.localScale = new Vector3(length / size.x, height / size.y, 1);
            piece.gameObject.SetActive(true);
        }

        private void HideFrom(int index)
        {
            for (int i = index; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            foreach (var piece in pool)
            {
                if (piece == null) continue;
                if (Application.isPlaying) Destroy(piece.gameObject);
                else DestroyImmediate(piece.gameObject);
            }
        }
    }
}

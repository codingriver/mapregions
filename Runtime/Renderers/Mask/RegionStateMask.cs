using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodingRiver.MapRegions
{
    public enum RegionState : byte
    {
        Empty = 0,
        Safe = 255,
        Warning = 204,
        Hazard = 127
    }

    /// <summary>Point-sampled state shared by the ground and minimap renderers.</summary>
    public sealed class RegionStateMask : IDisposable
    {
        private readonly byte[] pixels;
        private bool dirty;

        public RectInt Bounds { get; }
        public Texture2D Texture { get; private set; }

        public RegionStateMask(RectInt bounds)
        {
            if (bounds.width <= 0 || bounds.height <= 0 ||
                bounds.width > SystemInfo.maxTextureSize || bounds.height > SystemInfo.maxTextureSize)
                throw new ArgumentOutOfRangeException(nameof(bounds));
            Bounds = bounds;
            var format = SystemInfo.SupportsTextureFormat(TextureFormat.RG16) ? TextureFormat.RG16 : TextureFormat.RGBA32;
            Stride = format == TextureFormat.RG16 ? 2 : 4;
            pixels = new byte[checked(bounds.width * bounds.height * Stride)];
            Texture = new Texture2D(bounds.width, bounds.height, format, false, true)
            {
                name = "Region states",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.DontSave
            };
            Clear();
            Apply();
        }

        private int Stride { get; }

        public RegionState GetCellState(Vector2Int cell)
        {
            CheckAlive();
            return Bounds.Contains(cell) ? (RegionState)pixels[Index(cell)] : RegionState.Empty;
        }

        public void SetCellState(Vector2Int cell, RegionState state)
        {
            CheckAlive();
            if (!Bounds.Contains(cell)) return;
            int i = Index(cell);
            if (pixels[i] == (byte)state) return;
            pixels[i] = (byte)state;
            dirty = true;
        }

        public void SetCellStates(IEnumerable<Vector2Int> cells, RegionState state)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            foreach (var cell in cells) SetCellState(cell, state);
        }

        public void Fill(RectInt rect, RegionState state)
        {
            CheckAlive();
            for (int y = Mathf.Max(Bounds.yMin, rect.yMin); y < Mathf.Min(Bounds.yMax, rect.yMax); y++)
                for (int x = Mathf.Max(Bounds.xMin, rect.xMin); x < Mathf.Min(Bounds.xMax, rect.xMax); x++)
                    SetCellState(new Vector2Int(x, y), state);
        }

        public void Clear()
        {
            CheckAlive();
            Array.Clear(pixels, 0, pixels.Length);
            dirty = true;
        }

        public void Apply()
        {
            CheckAlive();
            if (!dirty) return;
            Texture.SetPixelData(pixels, 0);
            Texture.Apply(false);
            dirty = false;
        }

        public void Dispose()
        {
            if (Texture == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(Texture);
            else UnityEngine.Object.DestroyImmediate(Texture);
            Texture = null;
        }

        private void CheckAlive()
        {
            if (Texture == null) throw new ObjectDisposedException(nameof(RegionStateMask));
        }

        private int Index(Vector2Int cell) =>
            ((cell.y - Bounds.yMin) * Bounds.width + cell.x - Bounds.xMin) * Stride;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CodingRiver.MapRegions
{
    [DisallowMultipleComponent, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class MeshRegionOutlineRenderer : MonoBehaviour
    {
        [SerializeField] private Material farMaterial;
        [SerializeField, Min(0.001f)] private float farWidthScale = 1.7f;

        private readonly Mesh[] meshes = new Mesh[2];
        private MeshFilter targetFilter;
        private MeshRenderer targetRenderer;
        private Mesh previousMesh;
        private Material nearMaterial;
        private List<GridContour> contours = new List<GridContour>();
        private Vector2 cellSize = Vector2.one;
        private float width = 0.15f;
        private float repeatLength = 1f;
        private Color color = Color.white;
        private bool far;
        private bool dirty = true;

        public void SetCells(IEnumerable<Vector2Int> cells) => SetContours(GridContourBuilder.Build(cells));

        public void SetContours(IEnumerable<GridContour> value)
        {
            contours = new List<GridContour>(value ?? throw new ArgumentNullException(nameof(value)));
            dirty = true;
        }

        public void SetStyle(Vector2 gridCellSize, float lineWidth, Color lineColor, float uvRepeatLength = 1f)
        {
            cellSize = gridCellSize;
            width = lineWidth;
            color = lineColor;
            repeatLength = uvRepeatLength;
            dirty = true;
        }

        public void SetFarStyle(Material material, float widthScale)
        {
            if (!(widthScale > 0f) || float.IsInfinity(widthScale)) throw new ArgumentOutOfRangeException(nameof(widthScale));
            farMaterial = material;
            farWidthScale = widthScale;
            dirty = true;
        }

        public void SetFarLod(bool value)
        {
            if (far == value && !dirty) return;
            far = value;
            Rebuild();
        }

        public void Rebuild()
        {
            if (targetFilter == null)
            {
                targetFilter = GetComponent<MeshFilter>();
                targetRenderer = GetComponent<MeshRenderer>();
                previousMesh = targetFilter.sharedMesh;
                nearMaterial = targetRenderer.sharedMaterial;
            }

            if (dirty)
            {
                foreach (var cached in meshes)
                    if (cached != null) cached.Clear();
            }

            int level = far ? 1 : 0;
            var mesh = meshes[level];
            if (mesh == null)
            {
                mesh = new Mesh { name = far ? "Far region border" : "Region border", hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
                meshes[level] = mesh;
            }

            if (mesh.vertexCount == 0 && contours.Count > 0)
                ContourStrokeMeshBuilder.Build(mesh, contours, cellSize, width * (far ? farWidthScale : 1f), color, repeatLength);

            targetFilter.sharedMesh = mesh;
            targetRenderer.sharedMaterial = far && farMaterial != null ? farMaterial : nearMaterial;
            dirty = false;
        }

        public void Clear()
        {
            contours.Clear();
            dirty = true;
            Rebuild();
        }

        private void OnDestroy()
        {
            if (targetFilter != null) targetFilter.sharedMesh = previousMesh;
            if (targetRenderer != null) targetRenderer.sharedMaterial = nearMaterial;
            foreach (var mesh in meshes)
            {
                if (mesh == null) continue;
                if (Application.isPlaying) Destroy(mesh);
                else DestroyImmediate(mesh);
            }
        }
    }
}

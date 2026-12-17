using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CodingRiver.MapRegions.Tests
{
    public class MapRegionRenderingTests
    {
        [Test]
        public void RingIncludesHoleAndDisconnectedIsland()
        {
            var cells = new List<Vector2Int>();
            for (int y = -3; y < 2; y++)
                for (int x = -3; x < 2; x++)
                    if (x == -3 || x == 1 || y == -3 || y == 1) cells.Add(new Vector2Int(x, y));
            cells.Add(new Vector2Int(8, -7));

            var contours = GridContourBuilder.Build(cells);
            Assert.That(contours.Count, Is.EqualTo(3));
            Assert.That(contours.Count(c => c.IsHole), Is.EqualTo(1));
            Assert.That(contours.All(c => c.Points.Count == 4), Is.True);
        }

        [Test]
        public void DiagonallyTouchingCellsHaveTwoContours()
        {
            var contours = GridContourBuilder.Build(new[] { Vector2Int.zero, Vector2Int.one, Vector2Int.one });
            Assert.That(contours.Count, Is.EqualTo(2));
            Assert.That(contours.All(c => !c.IsHole && c.Points.Count == 4), Is.True);
        }

        [Test]
        public void EveryThreeByThreeGridKeepsItsOccupiedArea()
        {
            for (int bits = 0; bits < 512; bits++)
            {
                var cells = new List<Vector2Int>();
                for (int index = 0; index < 9; index++)
                    if ((bits & (1 << index)) != 0) cells.Add(new Vector2Int(index % 3, index / 3));

                float area = 0;
                foreach (var contour in GridContourBuilder.Build(cells))
                {
                    for (int i = 0; i < contour.Points.Count; i++)
                    {
                        var a = contour.Points[i];
                        var b = contour.Points[(i + 1) % contour.Points.Count];
                        area += (a.x * b.y - a.y * b.x) * 0.5f;
                    }
                }
                Assert.That(area, Is.EqualTo(cells.Count), $"Pattern {bits}");
            }
        }

        [Test]
        public void MeshClosesTheStripAndReusesCachedLod()
        {
            var go = new GameObject("Region mesh");
            try
            {
                var renderer = go.AddComponent<MeshRegionOutlineRenderer>();
                renderer.SetCells(new[] { Vector2Int.zero });
                renderer.SetStyle(new Vector2(3, 2), 0.2f, Color.white);
                renderer.Rebuild();
                var filter = go.GetComponent<MeshFilter>();
                var near = filter.sharedMesh;
                Assert.That(near.vertexCount, Is.EqualTo(10));
                Assert.That(near.triangles.Length, Is.EqualTo(24));
                Assert.That(near.vertices[0], Is.EqualTo(near.vertices[8]));
                renderer.SetFarLod(true);
                Assert.That(filter.sharedMesh.bounds.size.x, Is.GreaterThan(near.bounds.size.x));
                renderer.SetFarLod(false);
                Assert.That(filter.sharedMesh, Is.SameAs(near));
                renderer.Clear();
                Assert.That(filter.sharedMesh.vertexCount, Is.Zero);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void StateTextureClipsWritesAndUsesPointFiltering()
        {
            using var mask = new RegionStateMask(new RectInt(-4, -2, 13, 7));
            mask.Fill(new RectInt(-9, -4, 7, 6), RegionState.Warning);
            mask.SetCellState(new Vector2Int(-3, 0), RegionState.Safe);
            mask.Apply();
            Assert.That(mask.GetCellState(new Vector2Int(-4, -2)), Is.EqualTo(RegionState.Warning));
            Assert.That(mask.GetCellState(new Vector2Int(-3, 0)), Is.EqualTo(RegionState.Safe));
            Assert.That(mask.GetCellState(new Vector2Int(-5, -2)), Is.EqualTo(RegionState.Empty));
            Assert.That(mask.Texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(mask.Texture.GetRawTextureData<byte>()[0], Is.EqualTo(204));
        }

        [Test]
        public void IsolatedSafeCellDrawsABorder() => CheckMaskEdges(false);

        [Test]
        public void RectangleAndConcaveCornersStayOnTheOccupiedSide() => CheckMaskEdges(true);

        private static void CheckMaskEdges(bool multiCell)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.codingriver.mapregions/Runtime/Materials/RegionStateOverlay.mat");
            var cameraObject = new GameObject("Test camera", typeof(Camera));
            var surface = new GameObject("Test surface", typeof(MeshFilter), typeof(MeshRenderer));
            var mesh = new Mesh();
            var frame = new RenderTexture(100, 100, 24);
            var pixels = new Texture2D(100, 100, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            using var mask = new RegionStateMask(new RectInt(0, 0, 5, 5));

            try
            {
                if (multiCell) mask.Fill(new RectInt(1, 1, 3, 3), RegionState.Safe);
                else mask.SetCellState(new Vector2Int(2, 2), RegionState.Safe);
                mask.Apply();
                mesh.vertices = new[]
                {
                    Vector3.zero, Vector3.right * 5, Vector3.forward * 5, new Vector3(5, 0, 5)
                };
                mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
                mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                surface.GetComponent<MeshFilter>().sharedMesh = mesh;
                surface.GetComponent<MeshRenderer>().sharedMaterial = material;
                surface.AddComponent<RegionStateOverlayRenderer>().Bind(mask);

                var camera = cameraObject.GetComponent<Camera>();
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.orthographic = true;
                camera.orthographicSize = 2.5f;
                camera.transform.SetPositionAndRotation(new Vector3(2.5f, 4, 2.5f), Quaternion.Euler(90, 0, 0));
                camera.targetTexture = frame;
                void ReadFrame()
                {
                    camera.Render();
                    RenderTexture.active = frame;
                    pixels.ReadPixels(new Rect(0, 0, 100, 100), 0, 0);
                }

                ReadFrame();
                if (!multiCell)
                {
                    Assert.That(pixels.GetPixel(41, 50).g, Is.GreaterThan(pixels.GetPixel(36, 50).g + 0.15f));
                    return;
                }

                // 20 pixels per cell. A left/right swap draws the edge one cell too far inside.
                foreach (int edge in new[] { 21, 78 })
                {
                    int inside = edge == 21 ? 38 : 61;
                    Assert.That(pixels.GetPixel(edge, 50).g, Is.GreaterThan(pixels.GetPixel(inside, 50).g + 0.15f));
                    Assert.That(pixels.GetPixel(50, edge).g, Is.GreaterThan(pixels.GetPixel(50, inside).g + 0.15f));
                    foreach (int y in new[] { 21, 78 })
                        Assert.That(pixels.GetPixel(edge, y).g, Is.GreaterThan(0.15f));
                }

                // Remove each diagonal in turn. Only the matching corner of the central cell should light up.
                foreach (int x in new[] { 1, 3 })
                foreach (int y in new[] { 1, 3 })
                {
                    mask.Fill(new RectInt(1, 1, 3, 3), RegionState.Safe);
                    mask.SetCellState(new Vector2Int(x, y), RegionState.Empty);
                    mask.Apply();
                    ReadFrame();
                    int u = x == 1 ? 41 : 58;
                    int v = y == 1 ? 41 : 58;
                    Assert.That(pixels.GetPixel(u, v).g, Is.GreaterThan(pixels.GetPixel(99 - u, v).g + 0.15f));
                }
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(cameraObject);
                Object.DestroyImmediate(surface);
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(frame);
                Object.DestroyImmediate(pixels);
            }
        }

        [TestCase("RegionStateOverlay")]
        [TestCase("RegionOutlineMesh")]
        [TestCase("RegionOutlineMeshLod")]
        public void CopiedMaterialsHaveSupportedShaders(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                $"Packages/com.codingriver.mapregions/Runtime/Materials/{name}.mat");
            Assert.That(material, Is.Not.Null);
            Assert.That(material.shader.name, Is.EqualTo("CodingRiver/MapRegions/" + name));
            Assert.That(material.shader.isSupported, Is.True);
            Assert.That(ShaderUtil.ShaderHasError(material.shader), Is.False);
        }
    }
}

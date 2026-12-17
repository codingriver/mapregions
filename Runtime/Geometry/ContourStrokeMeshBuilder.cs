using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CodingRiver.MapRegions
{
    /// <summary>Builds the same kind of UV-mapped strip as the territory renderer, including closed joins.</summary>
    public static class ContourStrokeMeshBuilder
    {
        public static void Build(Mesh mesh, IEnumerable<GridContour> contours, Vector2 cellSize, float width,
            Color color, float repeatLength = 1f)
        {
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            if (contours == null) throw new ArgumentNullException(nameof(contours));
            if (!(width > 0) || !(cellSize.x > 0) || !(cellSize.y > 0) || !(repeatLength > 0) ||
                float.IsInfinity(width) || float.IsInfinity(cellSize.x) ||
                float.IsInfinity(cellSize.y) || float.IsInfinity(repeatLength))
                throw new ArgumentOutOfRangeException(nameof(width), "Cell dimensions, width and UV repeat must be positive and finite.");

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uvs = new List<Vector2>();
            var colors = new List<Color>();

            foreach (var contour in contours)
            {
                int first = vertices.Count;
                var points = contour.Points;
                float distance = 0;
                for (int i = 0; i <= points.Count; i++)
                {
                    var p = Vector2.Scale(points[i % points.Count], cellSize);
                    var previous = Vector2.Scale(points[(i + points.Count - 1) % points.Count], cellSize);
                    var next = Vector2.Scale(points[(i + 1) % points.Count], cellSize);
                    if (i > 0) distance += Vector2.Distance(previous, p);

                    var inNormal = Perpendicular((p - previous).normalized);
                    var outNormal = Perpendicular((next - p).normalized);
                    var miter = (inNormal + outNormal).normalized;
                    float projection = Vector2.Dot(miter, outNormal);
                    var offset = projection > 0.25f ? miter * (width * 0.5f / projection) : outNormal * (width * 0.5f);

                    vertices.Add(ToXZ(p - offset));
                    vertices.Add(ToXZ(p + offset));
                    uvs.Add(new Vector2(distance / repeatLength, 0));
                    uvs.Add(new Vector2(distance / repeatLength, 1));
                    colors.Add(color);
                    colors.Add(color);
                    if (i == points.Count) continue;

                    int v = first + 2 * i;
                    triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2);
                    triangles.Add(v + 2); triangles.Add(v + 1); triangles.Add(v + 3);
                }
            }

            mesh.Clear();
            mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
        }

        private static Vector2 Perpendicular(Vector2 v) => new Vector2(-v.y, v.x);
        private static Vector3 ToXZ(Vector2 v) => new Vector3(v.x, 0, v.y);
    }
}

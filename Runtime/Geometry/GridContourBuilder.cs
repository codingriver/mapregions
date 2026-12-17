using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace CodingRiver.MapRegions
{
    public sealed class GridContour
    {
        public ReadOnlyCollection<Vector2> Points { get; }
        public bool IsHole { get; }

        /// <summary>Use distinct points with an implicit closing edge. Outer rings wind counterclockwise in XY.</summary>
        public GridContour(IEnumerable<Vector2> points)
        {
            if (points == null) throw new ArgumentNullException(nameof(points));
            var loop = new List<Vector2>(points);
            if (loop.Count < 3) throw new ArgumentException("A contour needs at least three points.", nameof(points));
            double area = 0;
            for (int i = 0; i < loop.Count; i++)
            {
                Vector2 a = loop[i], b = loop[(i + 1) % loop.Count];
                if (a.Equals(b) || float.IsNaN(a.x) || float.IsNaN(a.y) ||
                    float.IsInfinity(a.x) || float.IsInfinity(a.y))
                    throw new ArgumentException("Contour points must be finite and consecutive points must differ.", nameof(points));
                area += (double)a.x * b.y - (double)a.y * b.x;
            }

            if (area == 0) throw new ArgumentException("The contour has no area.", nameof(points));
            IsHole = area < 0;
            Points = loop.AsReadOnly();
        }
    }

    /// <summary>Traces the exposed edges of unit grid cells. Corner-only contacts form separate rings.</summary>
    public static class GridContourBuilder
    {
        private readonly struct Edge
        {
            public Vector2Int Start { get; }
            public Vector2Int End { get; }

            public Edge(Vector2Int start, Vector2Int end)
            {
                Start = start;
                End = end;
            }
        }

        public static List<GridContour> Build(IEnumerable<Vector2Int> cells)
        {
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            var occupied = new HashSet<Vector2Int>(cells);
            var ordered = new List<Vector2Int>(occupied);
            ordered.Sort((a, b) => a.y == b.y ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));

            var edges = new List<Edge>();
            var outgoing = new Dictionary<Vector2Int, List<int>>();
            foreach (var cell in ordered)
            {
                var lowerRight = cell + Vector2Int.right;
                var upperLeft = cell + Vector2Int.up;
                var upperRight = lowerRight + Vector2Int.up;
                if (!occupied.Contains(cell + Vector2Int.down)) Add(cell, lowerRight);
                if (!occupied.Contains(lowerRight)) Add(lowerRight, upperRight);
                if (!occupied.Contains(upperLeft)) Add(upperRight, upperLeft);
                if (!occupied.Contains(cell + Vector2Int.left)) Add(upperLeft, cell);
            }

            var result = new List<GridContour>();
            var used = new bool[edges.Count];
            for (int seed = 0; seed < edges.Count; seed++)
            {
                if (used[seed]) continue;
                var ring = new List<Vector2Int>();
                int current = seed;
                do
                {
                    var edge = edges[current];
                    used[current] = true;
                    ring.Add(edge.Start);
                    if (edge.End == edges[seed].Start) break;
                    current = ChooseNext(outgoing[edge.End], edges, used, edge.End - edge.Start);
                    if (current < 0) throw new InvalidOperationException("Grid boundary failed to close.");
                }
                while (true);

                var corners = new List<Vector2>();
                for (int i = 0; i < ring.Count; i++)
                {
                    var previous = ring[(i + ring.Count - 1) % ring.Count];
                    var next = ring[(i + 1) % ring.Count];
                    if (ring[i] - previous != next - ring[i]) corners.Add(ring[i]);
                }
                result.Add(new GridContour(corners));
            }

            return result;

            void Add(Vector2Int start, Vector2Int end)
            {
                if (!outgoing.TryGetValue(start, out var indices))
                {
                    indices = new List<int>(2);
                    outgoing.Add(start, indices);
                }
                indices.Add(edges.Count);
                edges.Add(new Edge(start, end));
            }
        }

        private static int ChooseNext(List<int> candidates, List<Edge> edges, bool[] used, Vector2Int incoming)
        {
            int best = -1;
            int bestScore = int.MinValue;
            foreach (int candidate in candidates)
            {
                if (used[candidate]) continue;
                var next = edges[candidate].End - edges[candidate].Start;
                int turn = incoming.x * next.y - incoming.y * next.x;
                if (turn <= bestScore) continue;
                bestScore = turn;
                best = candidate;
            }
            return best;
        }
    }
}

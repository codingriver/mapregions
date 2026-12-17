using UnityEngine;

namespace CodingRiver.MapRegions.Samples
{
    public sealed class BattleRoyaleRegionOverlayDemo : MonoBehaviour
    {
        private const string Title = "大逃杀区域线";
        private const string Hint = "地面与小地图共用区域数据。";
        [SerializeField] private Font interfaceFont;
        private GUIStyle labelStyle;
        private GUIStyle hintStyle;
        private GUIStyle buttonStyle;
        [SerializeField] private Material regionMaterial;
        [SerializeField] private Material borderMaterial;

        private static readonly Rect MinimapBounds = new Rect(18f, -4.8f, 6f, 4f);
        private const float CameraPadding = 1.1f;

        private RegionStateMask mask;
        private MeshRegionOutlineRenderer border;
        private int phase;
        private bool showMesh;
        private Camera mapCamera;
        private float framedAspect;

        private void Start()
        {
            CreateMap();
            mask = new RegionStateMask(new RectInt(0, 0, Width, Height));
            Surface("Ground regions", regionMaterial, 0.11f).gameObject.AddComponent<RegionStateOverlayRenderer>().Bind(mask);
            Surface("Minimap base", terrainMaterial, 0.03f, MinimapBounds.width, MinimapBounds.height,
                MinimapBounds.xMin, MinimapBounds.yMin);
            Surface("Minimap overlay", regionMaterial, 0.15f, MinimapBounds.width, MinimapBounds.height,
                    MinimapBounds.xMin, MinimapBounds.yMin)
                .gameObject.AddComponent<RegionStateOverlayRenderer>().Bind(mask);

            var overlay = new GameObject("Optional mesh boundary");
            overlay.transform.SetParent(transform, false);
            overlay.transform.localPosition = Vector3.up * 0.2f;
            overlay.AddComponent<MeshRenderer>().sharedMaterial = borderMaterial;
            border = overlay.AddComponent<MeshRegionOutlineRenderer>();
            border.SetStyle(Vector2.one, 0.28f, new Color(0.7f, 1f, 0.64f));
            Refresh();
        }

        private void Refresh()
        {
            mask.Fill(mask.Bounds, RegionState.Hazard);
            var warning = new RectInt(phase + 1, phase + 1, Width - 2 * (phase + 1), Height - 2 * (phase + 1));
            mask.Fill(warning, RegionState.Warning);
            var safe = new RectInt(warning.x + 2, warning.y + 2, warning.width - 4, warning.height - 4);
            mask.Fill(safe, RegionState.Safe);
            mask.Apply();
            border.SetCells(Enumerate(safe));
            border.Rebuild();
            border.gameObject.SetActive(showMesh);
        }

        private void Controls()
        {
            if (mask == null) return;
            GUILayout.Label($"阶段 {phase + 1} / 4", labelStyle);
            if (GUILayout.Button("推进阶段", buttonStyle)) { phase = (phase + 1) % 4; Refresh(); }
            if (GUILayout.Button(showMesh ? "隐藏网格边界" : "显示网格边界", buttonStyle))
            {
                showMesh = !showMesh;
                border.gameObject.SetActive(showMesh);
            }
        }
        private void Release() => mask?.Dispose();

        private static System.Collections.Generic.IEnumerable<Vector2Int> Enumerate(RectInt rect)
        {
            foreach (var cell in rect.allPositionsWithin) yield return cell;
        }

        private Mesh surface;
        [SerializeField] private Shader terrainShader;
        private Material terrainMaterial;
        private Texture2D terrainTexture;
        private const int Width = 24;
        private const int Height = 16;

        private MeshRenderer Surface(string label, Material material, float level,
            float width = Width, float height = Height, float x = 0, float z = 0)
        {
            if (surface == null)
            {
                surface = new Mesh { name = "Sample ground quad" };
                surface.vertices = new[] { Vector3.zero, Vector3.right, Vector3.forward, Vector3.right + Vector3.forward };
                surface.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
                surface.uv4 = surface.uv;
                surface.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                surface.triangles = new[] { 0, 2, 1, 1, 2, 3 };
                surface.RecalculateNormals();
            }

            var obj = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = new Vector3(x, level, z);
            obj.transform.localScale = new Vector3(width, 1f, height);
            obj.GetComponent<MeshFilter>().sharedMesh = surface;
            var renderer = obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private void CreateMap()
        {
            terrainTexture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var dark = new Color(0.10f, 0.25f, 0.26f);
            var light = new Color(0.22f, 0.40f, 0.33f);
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float variation = Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.8f + ((x + y) % 2) * 0.16f;
                    terrainTexture.SetPixel(x, y, Color.Lerp(dark, light, variation));
                }
            terrainTexture.Apply(false);
            terrainMaterial = new Material(terrainShader) { mainTexture = terrainTexture };
            Surface("Map", terrainMaterial, 0);
            mapCamera = new GameObject("Sample camera", typeof(Camera)).GetComponent<Camera>();
            mapCamera.transform.SetParent(transform, false);
            mapCamera.transform.localRotation = Quaternion.Euler(90, 0, 0);
            mapCamera.orthographic = true;
            mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(0.038f, 0.068f, 0.092f);
            FrameMap();
        }

        private void LateUpdate()
        {
            if (mapCamera != null && !Mathf.Approximately(mapCamera.aspect, framedAspect))
                FrameMap();
        }

        private void FrameMap()
        {
            var min = Vector2.Min(Vector2.zero, MinimapBounds.min);
            var max = Vector2.Max(new Vector2(Width, Height), MinimapBounds.max);
            var center = (min + max) * 0.5f;
            var halfSize = (max - min) * 0.5f + Vector2.one * CameraPadding;

            framedAspect = mapCamera.aspect;
            mapCamera.transform.localPosition = new Vector3(center.x, 28f, center.y);
            mapCamera.orthographicSize = Mathf.Max(halfSize.y, halfSize.x / Mathf.Max(0.01f, framedAspect));
        }

        private void OnDestroy()
        {
            Release();
            if (surface != null) Destroy(surface);
            if (terrainMaterial != null) Destroy(terrainMaterial);
            if (terrainTexture != null) Destroy(terrainTexture);
        }

        private void OnGUI()
        {
            if (Event.current == null) return;
            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label) { font = interfaceFont, fontSize = 16 };
                hintStyle = new GUIStyle(labelStyle) { wordWrap = true };
                buttonStyle = new GUIStyle(GUI.skin.button)
                {
                    font = interfaceFont,
                    fontSize = 16,
                    fixedHeight = 28
                };
            }
            GUILayout.BeginArea(new Rect(16, 16, Mathf.Min(365f, (Screen.width - 32f) * 0.62f), 192), GUI.skin.box);
            GUILayout.Label(Title, labelStyle);
            GUILayout.Label(Hint, hintStyle);
            Controls();
            GUILayout.EndArea();
        }

    }
}

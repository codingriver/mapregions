using UnityEngine;

namespace CodingRiver.MapRegions.Samples
{
    public sealed class AllianceTerritoryOutlineDemo : MonoBehaviour
    {
        private const string Title = "联盟领土划线";
        private const string Hint = "切换远近线宽，查看领土连接。";
        [SerializeField] private Font interfaceFont;
        private GUIStyle labelStyle;
        private GUIStyle hintStyle;
        private GUIStyle buttonStyle;
        [SerializeField] private Material borderMaterial;
        [SerializeField] private Material farMaterial;

        private MeshRegionOutlineRenderer border;
        private bool far;
        private bool expanded;

        private void Start()
        {
            CreateMap();
            var borderObject = new GameObject("Territory outlines");
            borderObject.transform.SetParent(transform, false);
            borderObject.transform.localPosition = Vector3.up * 0.13f;
            borderObject.AddComponent<MeshRenderer>().sharedMaterial = borderMaterial;
            border = borderObject.AddComponent<MeshRegionOutlineRenderer>();
            border.SetStyle(Vector2.one, 0.35f, new Color(0.48f, 0.94f, 1f), 1.4f);
            border.SetFarStyle(farMaterial, 1.7f);
            UpdateTerritory();
        }

        private void UpdateTerritory()
        {
            var cells = new System.Collections.Generic.List<Vector2Int>();
            for (int y = 2; y < 14; y++)
                for (int x = 3; x < 14; x++)
                {
                    bool hole = x >= 6 && x < 11 && y >= 5 && y < 10;
                    if (!hole && !(x >= 11 && y >= 11)) cells.Add(new Vector2Int(x, y));
                }
            for (int y = 6; y < 9; y++)
                for (int x = expanded ? 13 : 17; x < 22; x++) cells.Add(new Vector2Int(x, y));
            border.SetCells(cells);
            border.Rebuild();
        }

        private void Controls()
        {
            if (border == null) return;
            if (GUILayout.Button(far ? "使用近景线宽" : "使用远景线宽", buttonStyle))
            {
                far = !far;
                border.SetFarLod(far);
            }
            if (GUILayout.Button(expanded ? "分离领土" : "连接领土", buttonStyle))
            {
                expanded = !expanded;
                UpdateTerritory();
            }
        }
        private void Release() { }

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
            var camera = new GameObject("Sample camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.transform.localPosition = new Vector3(Width * 0.5f, 28f, Height * 0.5f - 0.8f);
            camera.transform.localRotation = Quaternion.Euler(90, 0, 0);
            camera.orthographic = true;
            camera.orthographicSize = 11.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.038f, 0.068f, 0.092f);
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

using UnityEngine;

namespace CodingRiver.MapRegions.Samples
{
    public sealed class CityDistrictOutlineDemo : MonoBehaviour
    {
        private const string Title = "内城街区边界";
        private const string Hint = "绿色标记已占领，红色标记待占领。";
        [SerializeField] private Font interfaceFont;
        private GUIStyle labelStyle;
        private GUIStyle hintStyle;
        private GUIStyle buttonStyle;
        [SerializeField] private Sprite line;
        [SerializeField] private Sprite outer;
        [SerializeField] private Sprite inner;

        private SpriteRegionOutlineRenderer claimed;
        private SpriteRegionOutlineRenderer next;
        private int unlocked = 1;
        private static readonly RectInt[] Districts =
        {
            new RectInt(3, 3, 7, 5), new RectInt(5, 8, 5, 5),
            new RectInt(10, 5, 5, 8), new RectInt(15, 7, 6, 6)
        };

        private void Start()
        {
            CreateMap();
            claimed = CreateBorder("Claimed districts", new Color(0.45f, 1f, 0.64f));
            next = CreateBorder("Next district", new Color(1f, 0.32f, 0.33f));
            Refresh();
        }

        private SpriteRegionOutlineRenderer CreateBorder(string label, Color tint)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = Vector3.up * 0.1f;
            var renderer = obj.AddComponent<SpriteRegionOutlineRenderer>();
            renderer.SetSprites(line, outer, inner);
            renderer.SetStyle(Vector2.one, 0.43f, tint);
            return renderer;
        }

        private void Refresh()
        {
            var cells = new System.Collections.Generic.List<Vector2Int>();
            for (int i = 0; i < unlocked; i++)
                foreach (var cell in Districts[i].allPositionsWithin) cells.Add(cell);
            claimed.SetContours(GridContourBuilder.Build(cells));
            if (unlocked < Districts.Length)
                next.SetContours(GridContourBuilder.Build(Enumerate(Districts[unlocked])));
            else next.Clear();
        }

        private void Controls()
        {
            if (claimed == null) return;
            GUILayout.Label($"已占领街区 {unlocked} / {Districts.Length}", labelStyle);
            if (GUILayout.Button("占领下一个街区", buttonStyle) && unlocked < Districts.Length) { unlocked++; Refresh(); }
            if (GUILayout.Button("重置街区", buttonStyle)) { unlocked = 1; Refresh(); }
        }
        private void Release() { }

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

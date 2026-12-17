using UnityEngine;

namespace CodingRiver.MapRegions
{
    [DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
    public sealed class RegionStateOverlayRenderer : MonoBehaviour
    {
        private static readonly int MaskTexture = Shader.PropertyToID("_MaskTex");
        private MaterialPropertyBlock properties;

        /// <summary>Binds a caller-owned mask to any UV-aligned ground or minimap surface.</summary>
        public void Bind(RegionStateMask mask)
        {
            var target = GetComponent<MeshRenderer>();
            if (target == null) return;
            properties ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(properties);
            properties.SetTexture(MaskTexture, mask?.Texture != null ? mask.Texture : Texture2D.blackTexture);
            target.SetPropertyBlock(properties);
        }

        private void OnDestroy() => Bind(null);
    }
}

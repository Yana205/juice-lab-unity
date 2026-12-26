using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Drives the Sprite Dissolve shader on this renderer through a MaterialPropertyBlock: the material stays shared,
    /// no copy of it is ever made, and two sprites can be at different points of their dissolve.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class DissolveSprite : MonoBehaviour
    {
        static readonly int Dissolve = Shader.PropertyToID("_Dissolve");
        static readonly int EdgeWidth = Shader.PropertyToID("_EdgeWidth");
        static readonly int EdgeColor = Shader.PropertyToID("_EdgeColor");
        static readonly int NoiseTex = Shader.PropertyToID("_NoiseTex");

        [SerializeField] Texture2D noise;

        SpriteRenderer drawn;
        MaterialPropertyBlock block;

        /// <summary>0 shows the whole sprite, 1 hides it.</summary>
        public void Set(float dissolve, float edgeWidth, Color edgeColor)
        {
            if (drawn == null) drawn = GetComponent<SpriteRenderer>();
            block ??= new MaterialPropertyBlock();
            drawn.GetPropertyBlock(block);
            block.SetFloat(Dissolve, Mathf.Clamp01(dissolve));
            block.SetFloat(EdgeWidth, edgeWidth);
            block.SetColor(EdgeColor, edgeColor);
            if (noise != null) block.SetTexture(NoiseTex, noise);
            drawn.SetPropertyBlock(block);
        }
    }
}

using UnityEngine;

namespace JuiceLab
{
    /// <summary>Drives the Sprite Shine shader on this renderer through a MaterialPropertyBlock (no material copies).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ShineSweep : MonoBehaviour
    {
        static readonly int Shine = Shader.PropertyToID("_Shine");
        static readonly int ShineWidth = Shader.PropertyToID("_ShineWidth");

        SpriteRenderer drawn;
        MaterialPropertyBlock block;

        /// <summary>0 is before the sprite, 1 is after it; the band crosses the sprite in between.</summary>
        public void Set(float position, float width)
        {
            if (drawn == null) drawn = GetComponent<SpriteRenderer>();
            block ??= new MaterialPropertyBlock();
            drawn.GetPropertyBlock(block);
            block.SetFloat(Shine, Mathf.Clamp01(position));
            block.SetFloat(ShineWidth, Mathf.Max(0.02f, width));
            drawn.SetPropertyBlock(block);
        }
    }
}

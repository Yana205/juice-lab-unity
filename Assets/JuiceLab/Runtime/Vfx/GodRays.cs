using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Turns and fades the God Rays shader. The fade uses the renderer's colour; spin, count and strength go through a
    /// MaterialPropertyBlock. The renderer is switched off when the rays are invisible, so they cost nothing then.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class GodRays : MonoBehaviour
    {
        static readonly int Intensity = Shader.PropertyToID("_Intensity");
        static readonly int RayCount = Shader.PropertyToID("_RayCount");
        static readonly int Spin = Shader.PropertyToID("_Spin");

        [SerializeField] FeelSettings feel;

        SpriteRenderer drawn;
        MaterialPropertyBlock block;
        float spin;

        /// <summary>How visible the rays are, 0 to 1.</summary>
        public float Fade { get; private set; }

        public void SetFade(float fade)
        {
            Fade = Mathf.Clamp01(fade);
            Push();
        }

        void Awake() => SetFade(0f);

        void Update()
        {
            if (Fade <= 0f) return;
            spin = Mathf.Repeat(spin + feel.Values.raysSpeed * Time.deltaTime, 1000f);
            Push();
        }

        void Push()
        {
            if (drawn == null) drawn = GetComponent<SpriteRenderer>();
            drawn.enabled = Fade > 0f;
            if (!drawn.enabled) return;

            Color color = drawn.color;
            color.a = Fade;
            drawn.color = color;

            block ??= new MaterialPropertyBlock();
            drawn.GetPropertyBlock(block);
            FeelValues v = feel.Values;
            block.SetFloat(Intensity, v.raysIntensity);
            block.SetFloat(RayCount, v.raysCount);
            block.SetFloat(Spin, spin);
            drawn.SetPropertyBlock(block);
        }
    }
}

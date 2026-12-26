using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// The prize that comes out of the chest. It dissolves in (Sprite Dissolve shader), then a band of light crosses
    /// it (Sprite Shine shader). The two looks are two shared materials; the renderer switches between them and
    /// animates them with a MaterialPropertyBlock, so no material is ever copied.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(DissolveSprite), typeof(ShineSweep))]
    public class PrizeView : MonoBehaviour
    {
        [SerializeField] FeelSettings feel;
        [SerializeField] Material dissolveMaterial;
        [SerializeField] Material shineMaterial;

        SpriteRenderer picture;
        DissolveSprite dissolve;
        ShineSweep shine;

        FeelValues Feel => feel.Values;

        void Find()
        {
            if (picture != null) return;
            picture = GetComponent<SpriteRenderer>();
            dissolve = GetComponent<DissolveSprite>();
            shine = GetComponent<ShineSweep>();
        }

        public void Hide()
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
        }

        /// <summary>Rises out of the chest's mouth and appears.</summary>
        public void Reveal(Vector3 mouth, float seconds)
        {
            Find();
            gameObject.SetActive(true);
            StopAllCoroutines();
            bool dissolving = Feel.dissolveOn;
            picture.sharedMaterial = dissolving ? dissolveMaterial : shineMaterial;
            shine.Set(0f, Feel.shineWidth);
            Vector3 to = mouth + Vector3.up * Feel.prizeRise;
            Tween.Run(this, seconds, Ease.OutCubic, t =>
            {
                transform.position = Vector3.LerpUnclamped(mouth, to, t);
                float grow = Feel.squashOn ? Easing.Apply(Ease.OutBack, t) : t;
                transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.35f, 1f, grow);
                if (dissolving)
                {
                    picture.color = Color.white;
                    dissolve.Set(1f - t, Feel.dissolveEdgeWidth, Feel.dissolveEdgeColor);
                }
                else
                {
                    picture.color = new Color(1f, 1f, 1f, t);
                }
            });
        }

        /// <summary>A band of light crosses the prize once.</summary>
        public void Shine(float seconds)
        {
            Find();
            if (!Feel.shineOn || !gameObject.activeInHierarchy) return;
            picture.sharedMaterial = shineMaterial;
            Tween.Run(this, seconds, Ease.InOutQuad, t => shine.Set(t, Feel.shineWidth), () => shine.Set(0f, Feel.shineWidth));
        }

        public void FadeOut(float seconds)
        {
            Find();
            if (!gameObject.activeInHierarchy) return;
            Tween.Run(this, seconds, Ease.InQuad, t => picture.color = new Color(1f, 1f, 1f, 1f - t), Hide);
        }
    }
}

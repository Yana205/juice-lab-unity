using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Every picture the game shows, in one asset. The art in it now is stand-in art drawn by code.
    /// To put real art in, drop new sprites into these slots: nothing else changes.
    /// </summary>
    [CreateAssetMenu(menuName = "Juice Lab/Art Theme", fileName = "ArtTheme")]
    public class ArtTheme : ScriptableObject
    {
        [Header("Board")]
        [Tooltip("One sprite per tier, lowest first.")]
        public Sprite[] items = new Sprite[0];
        public Sprite cell;
        public Sprite boardFrame;
        public Sprite background;

        [Header("Reward")]
        public Sprite chestBase;
        public Sprite chestLid;
        public Sprite chestShadow;
        public Sprite prize;
        public Sprite coin;

        [Header("Effects")]
        public Sprite glow;
        public Sprite spark;
        public Sprite puff;
        [Tooltip("A plain white square: the dim, the flash and the quad the god rays are drawn on.")]
        public Sprite white;
        [Tooltip("Tileable grey noise for the dissolve.")]
        public Texture2D noise;

        [Header("UI")]
        public Sprite panel;
        public Sprite button;

        public Sprite Item(int tier) => items == null || items.Length == 0 ? null : items[Mathf.Clamp(tier - 1, 0, items.Length - 1)];
    }
}

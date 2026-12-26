using System;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Every "how much" of the juice, and every layer's on/off switch. A switch (bool ending in "On") owns the values
    /// below it, up to the next switch. The "when" of the reward lives in the RewardSequence asset, not here.
    /// The Feel Tuner draws this list as it is, so a new field shows up there with no extra code.
    /// </summary>
    [Serializable]
    public class FeelValues
    {
        [Header("Board")]
        [Tooltip("An item slides to its cell, in milliseconds.")]
        [Range(20f, 600f)] public float itemMoveMs = 120f;
        [Tooltip("A new item pops in, in milliseconds.")]
        [Range(20f, 800f)] public float itemSpawnMs = 240f;
        [Tooltip("A merged item's pop, in milliseconds.")]
        [Range(20f, 800f)] public float mergePopMs = 280f;
        [Tooltip("A delivered item flies to the order, in milliseconds.")]
        [Range(50f, 1200f)] public float deliverMs = 420f;
        [Tooltip("How big an item is while it is dragged.")]
        [Range(1f, 1.6f)] public float dragScale = 1.15f;

        [Header("Chest")]
        [Tooltip("How far above its place the chest starts its fall, in world units.")]
        [Range(1f, 14f)] public float chestDropHeight = 8f;
        [Tooltip("How far the lid jumps up as it opens, in world units.")]
        [Range(0f, 2f)] public float lidLift = 0.25f;
        [Tooltip("How far the lid swings open on its hinge, in degrees.")]
        [Range(0f, 110f)] public float lidTilt = 52f;
        [Tooltip("How far the prize rises out of the chest, in world units.")]
        [Range(0f, 4f)] public float prizeRise = 1.7f;

        [Header("Squash and stretch")]
        [Tooltip("Items, the chest and the wallet squash, stretch and pop. Off: they only move.")]
        public bool squashOn = true;
        [Tooltip("How big a merged item pops before it settles.")]
        [Range(0f, 1f)] public float mergePop = 0.35f;
        [Tooltip("How flat the chest gets when it lands (0.3 is 30% shorter).")]
        [Range(0f, 0.6f)] public float chestLandSquash = 0.28f;
        [Tooltip("How tall the chest stretches when the lid flies open.")]
        [Range(0f, 0.6f)] public float chestOpenStretch = 0.22f;
        [Tooltip("How much the wallet icon jumps for each coin that lands.")]
        [Range(0f, 0.8f)] public float walletPunch = 0.25f;

        [Header("Anticipation")]
        [Tooltip("The waiting chest rattles to ask for a tap.")]
        public bool anticipationOn = true;
        [Tooltip("How far the chest tilts in a rattle, in degrees.")]
        [Range(0f, 20f)] public float rattleDegrees = 7f;
        [Tooltip("Time between two rattles, in milliseconds.")]
        [Range(300f, 3000f)] public float rattleEveryMs = 1100f;

        [Header("Screen shake")]
        [Tooltip("The camera shakes when the chest lands and opens.")]
        public bool shakeOn = true;
        [Tooltip("How far the camera moves at the start of a shake, in world units.")]
        [Range(0f, 0.6f)] public float shakeAmplitude = 0.16f;
        [Tooltip("Shakes per second.")]
        [Range(5f, 60f)] public float shakeFrequency = 26f;

        [Header("Hit stop")]
        [Tooltip("The game freezes for a few frames at the tap, so the open hits harder. Its length is the HitStop step.")]
        public bool hitStopOn = true;

        [Header("God rays")]
        [Tooltip("Rays of light turn behind the chest.")]
        public bool raysOn = true;
        [Tooltip("How bright the rays are.")]
        [Range(0f, 2f)] public float raysIntensity = 0.85f;
        [Tooltip("How fast the rays turn, in turns per second.")]
        [Range(0f, 0.5f)] public float raysSpeed = 0.06f;
        [Tooltip("How many rays.")]
        [Range(4, 24)] public int raysCount = 12;

        [Header("Dim and flash")]
        [Tooltip("The board dims behind the chest.")]
        public bool dimOn = true;
        [Tooltip("How dark the dim is.")]
        [Range(0f, 1f)] public float dimAlpha = 0.62f;
        [Tooltip("A white flash when the lid opens.")]
        public bool flashOn = true;
        [Tooltip("How strong the flash is at its start.")]
        [Range(0f, 1f)] public float flashAlpha = 0.7f;

        [Header("Coins")]
        [Tooltip("Coins jump out of the chest. Off: the wallet is paid with no coins on screen.")]
        public bool coinsOn = true;
        [Tooltip("How many coins fly to the wallet.")]
        [Range(1, 24)] public int coinCount = 14;
        [Tooltip("How far the coins scatter around the chest, in world units.")]
        [Range(0.2f, 3f)] public float coinSpread = 1.5f;
        [Tooltip("Coins fly to the wallet on a curve. Off: a straight line.")]
        public bool coinArcOn = true;
        [Tooltip("How far the curve swings out, in world units.")]
        [Range(0f, 4f)] public float coinArcHeight = 1.4f;
        [Tooltip("Time between two coins leaving, in milliseconds.")]
        [Range(0f, 150f)] public float coinStaggerMs = 45f;

        [Header("Counter")]
        [Tooltip("The wallet number counts up with easing. Off: it jumps to the new total.")]
        public bool counterTickOn = true;

        [Header("Prize reveal")]
        [Tooltip("The prize appears through a noise dissolve with a glowing edge. Off: it fades in.")]
        public bool dissolveOn = true;
        [Tooltip("How wide the glowing edge of the dissolve is.")]
        [Range(0f, 0.3f)] public float dissolveEdgeWidth = 0.09f;
        [Tooltip("The colour of the glowing edge. Values above 1 look hotter.")]
        [ColorUsage(false, true)] public Color dissolveEdgeColor = new Color(2.2f, 1.5f, 0.5f, 1f);
        [Tooltip("A band of light sweeps across the prize and the wallet coin.")]
        public bool shineOn = true;
        [Tooltip("How wide the band of light is.")]
        [Range(0.02f, 0.6f)] public float shineWidth = 0.22f;

        [Header("Particles")]
        [Tooltip("Small coins and sparkles burst out of the chest.")]
        public bool sparklesOn = true;
        [Tooltip("Sparkles in the burst.")]
        [Range(0, 48)] public int sparkleCount = 22;
        [Tooltip("Small coins in the burst.")]
        [Range(0, 32)] public int coinBurstCount = 16;
        [Tooltip("A puff of dust when the chest lands and when items merge.")]
        public bool dustOn = true;
        [Tooltip("Puffs in one burst of dust.")]
        [Range(0, 24)] public int dustCount = 9;

        [Header("Sound")]
        [Tooltip("Every moment has a sound, made in code.")]
        public bool soundOn = true;
        [Tooltip("How loud.")]
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("Each coin sounds a little higher or lower than the last, by up to this much.")]
        [Range(0f, 0.3f)] public float pitchSpread = 0.08f;

        /// <summary>A copy that shares nothing with this one.</summary>
        public FeelValues Clone() => JsonUtility.FromJson<FeelValues>(JsonUtility.ToJson(this));

        /// <summary>Takes every value from another set.</summary>
        public void CopyFrom(FeelValues other) => JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(other), this);

        public bool SameAs(FeelValues other) => other != null && JsonUtility.ToJson(this) == JsonUtility.ToJson(other);
    }
}

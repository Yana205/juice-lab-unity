using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// The performance budget for a mid Android phone at 60 fps. The game obeys it at run time (the particle cap),
    /// the perf overlay shows it, and Juice Lab ▸ Budget Check and the tests fail when a prefab or texture breaks it.
    /// </summary>
    [CreateAssetMenu(menuName = "Juice Lab/Perf Budget", fileName = "PerfBudget")]
    public class PerfBudget : ScriptableObject
    {
        [Tooltip("Frames per second to hold.")]
        [Range(30, 120)] public int targetFps = 60;
        [Tooltip("Particles alive at once, all effects together. A burst over this is cut down.")]
        [Min(0)] public int maxParticlesAlive = 160;
        [Tooltip("The Max Particles of one particle prefab.")]
        [Min(0)] public int maxParticlesPerPrefab = 64;
        [Tooltip("Longest side of a texture, in pixels.")]
        [Min(16)] public int maxTextureSize = 512;
        [Tooltip("Coin sprites flying at once.")]
        [Min(1)] public int maxFlyingCoins = 24;
        [Tooltip("SetPass calls in a frame: how often the GPU has to switch shader or material. This is the costly part of drawing. Red on the overlay when passed.")]
        [Min(1)] public int maxSetPassCalls = 30;
        [Tooltip("Draw batches in a frame. With the SRP Batcher every sprite is its own small batch, so this number is high and cheap. Red on the overlay when passed.")]
        [Min(1)] public int maxBatches = 120;
        [Tooltip("See-through layers that cover the whole screen at once (dim, rays, flash). Each one redraws every pixel.")]
        [Min(1)] public int maxFullScreenLayers = 3;
    }
}

using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    public enum VfxKind { CoinBurst, Sparkle, Dust }

    /// <summary>
    /// Every particle in the game comes from here. Each effect is one Particle System that lives for the whole scene
    /// and is told to emit at a point, so nothing is created or destroyed during play (the cheapest kind of pool).
    /// Before a burst it asks the budget how many particles are still allowed, and cuts the burst down to that.
    /// </summary>
    public class Particles : MonoBehaviour
    {
        [SerializeField] PerfBudget budget;
        [Tooltip("One prefab per effect, in the order of VfxKind: CoinBurst, Sparkle, Dust.")]
        [SerializeField] ParticleSystem[] prefabs = new ParticleSystem[0];

        ParticleSystem[] systems;
        ParticleBudget limit;
        int startedThisFrame, startedFrame = -1;

        /// <summary>
        /// Particles alive right now, all effects together. A Particle System only counts a new particle after its
        /// next update, so the ones started this frame are added by hand; without that, ten bursts in one frame
        /// would each see an empty budget.
        /// </summary>
        public int Alive
        {
            get
            {
                int alive = Time.frameCount == startedFrame ? startedThisFrame : 0;
                if (systems != null)
                    foreach (ParticleSystem system in systems)
                        if (system != null) alive += system.particleCount;
                return alive;
            }
        }

        /// <summary>Particles that were asked for but not started, because the budget was full.</summary>
        public int Dropped { get; private set; }

        public int Max => budget != null ? budget.maxParticlesAlive : 0;

        void Awake()
        {
            limit = new ParticleBudget(Max);
            systems = new ParticleSystem[prefabs.Length];
            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] == null) continue;
                systems[i] = Instantiate(prefabs[i], transform);
                systems[i].name = prefabs[i].name;
            }
        }

        /// <summary>Bursts an effect at a point. Returns how many particles really started.</summary>
        public int Burst(VfxKind kind, Vector3 at, int count)
        {
            int index = (int)kind;
            if (systems == null || index >= systems.Length || systems[index] == null || count <= 0) return 0;
            if (limit == null || limit.Max != Max) limit = new ParticleBudget(Max);

            int granted = limit.Grant(count, Alive);
            Dropped += count - granted;
            if (granted <= 0) return 0;

            var emit = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
            systems[index].Emit(emit, granted);
            if (Time.frameCount != startedFrame)
            {
                startedFrame = Time.frameCount;
                startedThisFrame = 0;
            }
            startedThisFrame += granted;
            return granted;
        }
    }
}

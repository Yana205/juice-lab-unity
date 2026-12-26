using UnityEditor;
using UnityEngine;

namespace JuiceLab.EditorTools
{
    /// <summary>
    /// Builds the three particle prefabs from code: CoinBurst, Sparkle, DustPuff (in the order of VfxKind).
    /// None of them emits by itself: the Particles script tells them how many to emit and where, after asking the budget.
    /// Max Particles on each is the hard cap the budget check reads.
    /// </summary>
    public static class VfxPrefabs
    {
        public static ParticleSystem[] Build(string folder, Material coin, Material spark, Material puff)
        {
            return new[]
            {
                Save(CoinBurst(coin), folder),
                Save(Sparkle(spark), folder),
                Save(DustPuff(puff), folder),
            };
        }

        /// <summary>Small coins that shoot up out of the chest and fall back down.</summary>
        static ParticleSystem CoinBurst(Material material)
        {
            ParticleSystem system = Make("CoinBurst", material, maxParticles: 48);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.05f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 8.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.38f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 1.9f;

            // A fan that opens upward: 120 degrees of a circle, turned so its middle points up.
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;
            shape.arc = 120f;
            shape.rotation = new Vector3(0f, 0f, 30f);

            ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-6f, 6f);

            FadeOut(system, Color.white, 0.75f);
            return system;
        }

        /// <summary>Bright four-point stars that fly out in every direction and shrink away.</summary>
        static ParticleSystem Sparkle(Material material)
        {
            ParticleSystem system = Make("Sparkle", material, maxParticles: 48);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.7f), new Color(1f, 0.78f, 0.24f));

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            ParticleSystem.LimitVelocityOverLifetimeModule slow = system.limitVelocityOverLifetime;
            slow.enabled = true;
            slow.drag = 2.5f;

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            return system;
        }

        /// <summary>Soft puffs that roll out low along the ground and fade.</summary>
        static ParticleSystem DustPuff(Material material)
        {
            ParticleSystem system = Make("DustPuff", material, maxParticles: 36);
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);

            // The upper half of a circle, squashed flat, so the dust spreads sideways more than up.
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.3f;
            shape.arc = 180f;
            shape.scale = new Vector3(1f, 0.35f, 1f);

            ParticleSystem.LimitVelocityOverLifetimeModule slow = system.limitVelocityOverLifetime;
            slow.enabled = true;
            slow.drag = 3.5f;

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.5f));

            FadeOut(system, new Color(1f, 0.953f, 0.84f, 0.7f), 0.2f);
            return system;
        }

        static ParticleSystem Make(string name, Material material, int maxParticles)
        {
            var made = new GameObject(name, typeof(ParticleSystem));
            var system = made.GetComponent<ParticleSystem>();

            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Local;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f; // nothing by itself: the Particles script asks for each burst

            var renderer = made.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = SortOrder.Particles;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return system;
        }

        /// <summary>Holds the colour, then fades to nothing from holdUntil (0 to 1 of the particle's life).</summary>
        static void FadeOut(ParticleSystem system, Color color, float holdUntil)
        {
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(color.a, holdUntil), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
        }

        static ParticleSystem Save(ParticleSystem system, string folder)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(system.gameObject, $"{folder}/{system.name}.prefab");
            Object.DestroyImmediate(system.gameObject);
            return prefab.GetComponent<ParticleSystem>();
        }
    }
}

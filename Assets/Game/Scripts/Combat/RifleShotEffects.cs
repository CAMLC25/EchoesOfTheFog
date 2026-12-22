using UnityEngine;
using UnityEngine.Rendering;

namespace EchoesOfTheFog.Combat
{
    internal sealed class RifleShotEffects
    {
        private readonly LineRenderer tracer;
        private readonly Light muzzleLight;
        private readonly Material particleMaterial;
        private readonly Texture2D particleTexture;
        private readonly ParticleSystem particles;
        private float flashUntil, traceUntil;
        private int shots;
        private static readonly Color TraceHead = new Color(1f, .79f, .48f, .46f);
        private static readonly Color TraceTail = new Color(1f, .59f, .23f, .03f);

        internal RifleShotEffects(Transform parent, LineRenderer tracer, Light muzzleLight)
        {
            this.tracer = tracer;
            this.muzzleLight = muzzleLight;
            if (tracer != null)
            {
                tracer.startWidth = .008f;
                tracer.endWidth = .003f;
                tracer.shadowCastingMode = ShadowCastingMode.Off;
                if (tracer.sharedMaterial != null)
                {
                    particleTexture = CreateParticleTexture();
                    particleMaterial = new Material(tracer.sharedMaterial) { mainTexture = particleTexture };
                    particles = CreateParticles(parent, particleMaterial);
                }
            }
            if (muzzleLight != null)
            {
                muzzleLight.color = new Color(1f, .67f, .36f);
                muzzleLight.range = 1.75f;
                muzzleLight.intensity = 1.15f;
            }
            Clear();
        }

        internal void Tick()
        {
            if (muzzleLight != null) muzzleLight.enabled = Time.time < flashUntil;
            if (tracer == null) return;
            float fade = Mathf.Clamp01((traceUntil - Time.time) / .033f);
            tracer.enabled = fade > 0;
            if (!tracer.enabled) return;
            tracer.startColor = TraceHead * new Color(1, 1, 1, fade);
            tracer.endColor = TraceTail * new Color(1, 1, 1, fade);
        }

        internal void Play(Vector3 muzzle, Vector3 end, bool muzzleObstructed, bool didHit,
            Vector3 normal, bool damageable, bool metal)
        {
            Vector3 travel = end - muzzle;
            Vector3 forward = travel.normalized;
            if (!muzzleObstructed)
            {
                flashUntil = Time.time + .032f;
                if (tracer != null && shots++ % 3 == 0 && travel.sqrMagnitude > 9f)
                {
                    tracer.SetPosition(0, muzzle + forward * .65f);
                    tracer.SetPosition(1, muzzle + forward * Mathf.Min(3.2f, travel.magnitude));
                    traceUntil = Time.time + .033f;
                }
                Emit(muzzle + forward * .035f, forward * .8f, .026f, .15f, new Color(1, .84f, .56f, .98f));
                Emit(muzzle + forward * .085f, forward * 1.2f, .028f, .12f, new Color(1, .51f, .18f, .66f));
                Emit(muzzle + forward * .21f, forward * 1.2f + Vector3.up * .55f, .22f, .13f, new Color(.60f, .58f, .53f, .24f));
            }
            if (didHit && !damageable) Impact(end, normal, metal);
            Tick();
        }

        private void Impact(Vector3 point, Vector3 normal, bool metal)
        {
            Vector3 tangent = Vector3.Cross(normal, Vector3.up);
            if (tangent.sqrMagnitude < .01f) tangent = Vector3.Cross(normal, Vector3.right);
            tangent.Normalize();
            Vector3 bitangent = Vector3.Cross(normal, tangent);
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 2.4f;
                Vector3 spread = tangent * Mathf.Cos(angle) + bitangent * Mathf.Sin(angle);
                Vector3 direction = normal + spread * .7f;
                Emit(point + normal * .035f, direction * (metal ? 3.4f : .65f), metal ? .10f : .29f,
                    metal ? .032f : .14f, metal ? new Color(1, .64f, .29f, .93f) : new Color(.59f, .50f, .40f, .48f));
            }
        }

        private void Emit(Vector3 position, Vector3 velocity, float lifetime, float size, Color color)
        {
            if (particles == null) return;
            particles.Emit(new ParticleSystem.EmitParams
            {
                position = position, velocity = velocity, startLifetime = lifetime, startSize = size, startColor = color
            }, 1);
        }

        internal void Clear()
        {
            flashUntil = traceUntil = 0;
            if (tracer != null) tracer.enabled = false;
            if (muzzleLight != null) muzzleLight.enabled = false;
            if (particles != null) particles.Clear();
        }

        internal void Dispose()
        {
            if (particleMaterial != null) Object.Destroy(particleMaterial);
            if (particleTexture != null) Object.Destroy(particleTexture);
        }

        private static ParticleSystem CreateParticles(Transform parent, Material material)
        {
            var root = new GameObject("Rifle shot particles");
            root.transform.SetParent(parent, false);
            var system = root.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var color = system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.7f, .3f), new GradientAlphaKey(0, 1) });
            color.color = fade;
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Play();
            return system;
        }

        private static Texture2D CreateParticleTexture()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2((x + .5f) / size, (y + .5f) / size) * 2 - Vector2.one;
                float alpha = 1 - Mathf.SmoothStep(0, 1, point.magnitude);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}

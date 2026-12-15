using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// <summary>
    /// Makes falling flakes float: below the water's surface each one brakes, then drifts and barely sinks. Needs a
    /// particle system that simulates in the world.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class FlakeFloat : MonoBehaviour
    {
        // How quickly water takes a flake's speed away.
        private const float Brake = 12f;
        // Metres under the surface that flakes hang at, so that the tank's rim does not hide them.
        private const float Shallowest = 0.015f;
        private const float Deepest = 0.07f;
        // Metres a second.
        private const float Settle = 0.03f;
        private const float Sink = 0.004f;
        private const float Drift = 0.015f;
        private const float Wobble = 0.008f;

        private ParticleSystem _system;
        private ParticleSystem.Particle[] _particles;

        /// The height of the water's surface in the world. Nothing floats until it is set.
        public float Surface { get; set; } = float.NegativeInfinity;

        private void Awake()
        {
            _system = GetComponent<ParticleSystem>();
            _particles = new ParticleSystem.Particle[_system.main.maxParticles];
        }

        private void LateUpdate()
        {
            float fallen = -Physics.gravity.y * _system.main.gravityModifier.constant * Time.deltaTime;
            float braking = 1f - Mathf.Exp(-Brake * Time.deltaTime);
            int count = _system.GetParticles(_particles);
            for (int i = 0; i < count; i++)
            {
                float depth = Surface - _particles[i].position.y;
                if (depth < 0f) continue;

                // Each flake's own numbers, steady for as long as it lives.
                float own = _particles[i].randomSeed % 1000 / 1000f;
                float other = _particles[i].randomSeed / 1000 % 1000 / 1000f;
                float phase = Time.time * (1f + own) + other * 6.3f;
                Vector3 floating = new Vector3(
                    (other - 0.5f) * 2f * Drift + Mathf.Sin(phase) * Wobble,
                    depth < Mathf.Lerp(Shallowest, Deepest, own) ? -Settle : -Sink,
                    (own - 0.5f) * Drift + Mathf.Cos(phase) * Wobble);
                // Gravity has just been added, and water holds a flake up.
                Vector3 velocity = _particles[i].velocity + Vector3.up * fallen;
                _particles[i].velocity = Vector3.Lerp(velocity, floating, braking);
            }

            _system.SetParticles(_particles, count);
        }
    }
}

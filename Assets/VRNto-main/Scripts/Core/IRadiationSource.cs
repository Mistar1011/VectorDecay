using UnityEngine;

namespace NTO.Radiation
{
    public interface IRadiationTarget
    {
        bool OnParticleHit(ParticleCore core, int index, RaycastHit hit);
    }

    public interface IRadiationSource
    {
        EmissionMode Mode { get; set; }
        float ParticlesPerSecond { get; set; }
        float ParticleSpeed { get; set; }
        float ParticleEnergy { get; set; }

        void Emit(ParticleCore core, float dt);
    }

    public interface IPrimaryEmitter : IRadiationSource, IEditable { }

    public enum EmissionMode
    {
        Isotropic = 0,
        Cone = 1,
        Ray = 2
    }

    public enum ParticleCharge
    {
        Positive = 0,
        Negative = 1,
        Neutral = 2,
        Mixed = 3
    }

    public static class EmissionMath
    {
        public static Vector3 RandomDirectionSphere()
        {
            float z = Random.value * 2f - 1f;
            float phi = Random.value * 2f * Mathf.PI;
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
            return new Vector3(r * Mathf.Cos(phi), z, r * Mathf.Sin(phi));
        }

        public static Vector3 RandomInCone(Vector3 axis, float halfAngleRad)
        {
            float cosMax = Mathf.Cos(halfAngleRad);
            float z = Random.value * (1f - cosMax) + cosMax;
            float phi = Random.value * 2f * Mathf.PI;
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - z * z));
            Vector3 local = new Vector3(r * Mathf.Cos(phi), r * Mathf.Sin(phi), z);
            return Quaternion.LookRotation(axis) * local;
        }

        public static float SampleLifetime(float meanLife)
        {
            float u = Mathf.Max(1e-4f, Random.value);
            return Mathf.Clamp(-meanLife * Mathf.Log(u), 0.1f, meanLife * 5f);
        }

        public static float SampleCharge(ParticleCharge c)
        {
            switch (c)
            {
                case ParticleCharge.Positive: return 1f;
                case ParticleCharge.Negative: return -1f;
                case ParticleCharge.Neutral: return 0f;
                default:
                    float r = Random.value;
                    return r < 0.34f ? 1f : (r < 0.67f ? -1f : 0f);
            }
        }
    }
}

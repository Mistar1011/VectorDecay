using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

namespace NTO.Radiation
{
    [DefaultExecutionOrder(-100)]
    public class RadiationManager : MonoBehaviour, ISimulation
    {
        [Header("Pool")]
        [SerializeField] int capacity = 30000;
        [SerializeField] LayerMask collisionMask = ~0;

        [Header("Fixed substep")]
        [SerializeField, Min(0.001f)] float fixedDt = 0.02f;
        [SerializeField, Min(1)] int maxSubstepsPerFrame = 8;

        [Header("Rendering")]
        [SerializeField] Mesh particleMesh;
        [SerializeField] Material particleMaterial;
        [SerializeField, Min(0.005f)] float particleBaseSize = 0.09f;

        [Header("Safety")]
        [SerializeField, Min(1f)] float maxTimeScale = 4f;
        [SerializeField, Min(1)] int maxParticlesPerStep = 5000;

        public static RadiationManager Instance { get; private set; }

        public static RadiationManager FindAlive() =>
            Instance != null ? Instance : FindAnyObjectByType<RadiationManager>();

        readonly Dictionary<Collider, IRadiationTarget> targets = new Dictionary<Collider, IRadiationTarget>();
        readonly List<IRadiationSource> sources = new List<IRadiationSource>();
        readonly List<RadiationMagnet> magnets = new List<RadiationMagnet>();
        readonly List<RadiationModerator> moderators = new List<RadiationModerator>();
        readonly List<RadiationAbsorber> absorbers = new List<RadiationAbsorber>();
        readonly List<RadiationDosimeter> dosimeters = new List<RadiationDosimeter>();
        readonly List<IDoseReadout> doseReadouts = new List<IDoseReadout>();
        readonly HashSet<IRadiationTarget> uniqueTargets = new HashSet<IRadiationTarget>();

        ParticleCore core;
        float timeScale = 1f;
        int emittedTotal;
        readonly System.Diagnostics.Stopwatch stepWatch = new System.Diagnostics.Stopwatch();

        public bool Paused { get; set; }
        public float TimeScale
        {
            get => timeScale;
            set => timeScale = float.IsFinite(value) ? Mathf.Clamp(value, MinTimeScale, maxTimeScale) : 1f;
        }
        public float MinTimeScale => 0.1f;
        public float MaxTimeScale => maxTimeScale;
        public int ActiveParticles => core != null ? core.Count : 0;
        public int Capacity => capacity;
        public int EmittedTotal => emittedTotal;
        public int AbsorbedTotal => core != null ? core.AbsorbedTotal : 0;
        public int ExpiredTotal => core != null ? core.ExpiredTotal : 0;
        public int RegisteredObjects => uniqueTargets.Count;
        public int ActiveSources => sources.Count;
        public int SimulatedObjects =>
            uniqueTargets.Count + magnets.Count + moderators.Count + absorbers.Count + dosimeters.Count + sources.Count;
        public float LastStepMs { get; private set; }
        public IReadOnlyList<IDoseReadout> DoseReadouts => doseReadouts;
        public IReadOnlyList<IRadiationSource> Sources => sources;
        public event Action OnSimulationReset;

        public ParticleCore Core => core;

        const int Batch = 1023;
        readonly Matrix4x4[] matrixBatch = new Matrix4x4[Batch];
        readonly Vector4[] colorBatch = new Vector4[Batch];
        NativeArray<Matrix4x4> nativeMatrices;
        NativeArray<Vector4> nativeColors;
        MaterialPropertyBlock mpb;
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            Instance = this;
            SimulationLocator.Current = this;
            core = new ParticleCore(capacity, collisionMask);
            mpb = new MaterialPropertyBlock();
            nativeMatrices = new NativeArray<Matrix4x4>(capacity, Allocator.Persistent);
            nativeColors = new NativeArray<Vector4>(capacity, Allocator.Persistent);

            if (particleMesh == null) particleMesh = ProceduralMeshes.CreateParticleSphere();
            if (particleMaterial == null) particleMaterial = MaterialLibrary.Particle();
            if (particleMaterial != null) particleMaterial.enableInstancing = true;
        }

        void OnDestroy()
        {
            core?.Dispose();
            core = null;
            if (nativeMatrices.IsCreated) nativeMatrices.Dispose();
            if (nativeColors.IsCreated) nativeColors.Dispose();
            if (Instance == this) Instance = null;
            if (ReferenceEquals(SimulationLocator.Current, this)) SimulationLocator.Current = null;
        }

        public void Register(Collider collider, IRadiationTarget target)
        {
            if (collider != null && target != null)
            {
                targets[collider] = target;
                uniqueTargets.Add(target);
            }
        }

        public void Unregister(Collider collider)
        {
            if (collider == null) return;
            if (targets.TryGetValue(collider, out var t))
            {
                targets.Remove(collider);
                if (!targets.ContainsValue(t)) uniqueTargets.Remove(t);
            }
        }

        public void RegisterSource(IRadiationSource src) { if (src != null && !sources.Contains(src)) sources.Add(src); }
        public void UnregisterSource(IRadiationSource src) => sources.Remove(src);

        public void RegisterMagnet(RadiationMagnet m) { if (!magnets.Contains(m)) magnets.Add(m); }
        public void UnregisterMagnet(RadiationMagnet m) => magnets.Remove(m);
        public void RegisterModerator(RadiationModerator m) { if (!moderators.Contains(m)) moderators.Add(m); }
        public void UnregisterModerator(RadiationModerator m) => moderators.Remove(m);
        public void RegisterAbsorber(RadiationAbsorber a) { if (!absorbers.Contains(a)) absorbers.Add(a); }
        public void UnregisterAbsorber(RadiationAbsorber a) => absorbers.Remove(a);
        public void RegisterDosimeter(RadiationDosimeter d) { if (!dosimeters.Contains(d)) dosimeters.Add(d); }
        public void UnregisterDosimeter(RadiationDosimeter d) => dosimeters.Remove(d);
        public void RegisterReadout(IDoseReadout r) { if (r != null && !doseReadouts.Contains(r)) doseReadouts.Add(r); }
        public void UnregisterReadout(IDoseReadout r) => doseReadouts.Remove(r);

        public void ResetSimulation()
        {
            core?.Dispose();
            core = new ParticleCore(capacity, collisionMask);
            emittedTotal = 0;
            OnSimulationReset?.Invoke();
        }

        void Update()
        {
            if (!Paused && core != null)
            {
                stepWatch.Restart();
                float dt = Mathf.Min(Time.deltaTime, fixedDt * maxSubstepsPerFrame / Mathf.Max(1f, TimeScale)) * TimeScale;
                if (dt > 1e-5f) Physics.SyncTransforms();
                int steps = 0;
                while (dt > 1e-5f && steps < maxSubstepsPerFrame)
                {
                    float step = Mathf.Min(fixedDt, dt);
                    StepOnce(step);
                    dt -= step;
                    steps++;
                }
                stepWatch.Stop();
                LastStepMs = (float)stepWatch.Elapsed.TotalMilliseconds;
            }
            RenderParticles();
        }

        void StepOnce(float dt)
        {
            core.ClearZones();
            for (int i = 0; i < magnets.Count; i++)
            {
                var m = magnets[i];
                if (m == null || !m.isActiveAndEnabled || m.FieldCollider == null) continue;
                core.AddMagnet(new ParticleCore.MagnetZone(m.FieldCollider, SafeField(m.CurrentField)));
            }
            for (int i = 0; i < moderators.Count; i++)
            {
                var m = moderators[i];
                if (m == null || !m.isActiveAndEnabled || m.ZoneCollider == null) continue;
                float drag = m.DragCoefficient;
                if (float.IsFinite(drag) && drag > 0f)
                    core.AddModerator(new ParticleCore.ModeratorZone(m.ZoneCollider, Mathf.Min(drag, 20f)));
            }
            for (int i = 0; i < absorbers.Count; i++)
            {
                var a = absorbers[i];
                if (a == null || !a.isActiveAndEnabled || a.BoxZone == null) continue;
                core.AddAbsorber(new ParticleCore.AbsorberZone(
                    a.transform, a.BoxZone.center, a.BoxZone.size * 0.5f, a.LinearAttenuationMu * a.Density));
            }
            for (int i = 0; i < dosimeters.Count; i++)
            {
                var d = dosimeters[i];
                if (d == null || !d.isActiveAndEnabled) continue;
                core.AddDosimeter(new ParticleCore.DosimeterZone(d.WorldCenter, d.WorldRadius, d.RecordHit));
            }

            int budget = maxParticlesPerStep;
            for (int i = 0; i < sources.Count && budget > 0; i++)
            {
                int before = core.Count;
                sources[i].Emit(core, dt);
                int spawned = core.Count - before;
                emittedTotal += spawned;
                budget -= spawned;
            }

            core.Step(dt, targets);
        }

        static Vector3 SafeField(Vector3 f)
        {
            if (!float.IsFinite(f.x) || !float.IsFinite(f.y) || !float.IsFinite(f.z)) return Vector3.zero;
            return Vector3.ClampMagnitude(f, 20f);
        }

        void RenderParticles()
        {
            if (core == null || particleMesh == null || particleMaterial == null) return;
            int n = core.Count;
            if (n == 0) return;

            if (!nativeMatrices.IsCreated || nativeMatrices.Length < n)
            {
                if (nativeMatrices.IsCreated) nativeMatrices.Dispose();
                if (nativeColors.IsCreated) nativeColors.Dispose();
                int cap = Mathf.Max(n, capacity);
                nativeMatrices = new NativeArray<Matrix4x4>(cap, Allocator.Persistent);
                nativeColors = new NativeArray<Vector4>(cap, Allocator.Persistent);
            }

            JobHandle rh = core.ScheduleRenderBuild(particleBaseSize, nativeMatrices, nativeColors);
            rh.Complete();

            for (int offset = 0; offset < n; offset += Batch)
            {
                int count = Mathf.Min(Batch, n - offset);
                NativeArray<Matrix4x4>.Copy(nativeMatrices, offset, matrixBatch, 0, count);
                NativeArray<Vector4>.Copy(nativeColors, offset, colorBatch, 0, count);
                mpb.SetVectorArray(ColorId, colorBatch);
                Graphics.DrawMeshInstanced(particleMesh, 0, particleMaterial, matrixBatch, count, mpb,
                    ShadowCastingMode.Off, false, 0, null, LightProbeUsage.Off);
            }
        }
    }
}

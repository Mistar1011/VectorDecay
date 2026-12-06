using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace NTO.Radiation
{
    public class ParticleCore : IDisposable
    {
        public int Capacity { get; }
        public int Count { get; private set; }

        NativeArray<float3> pos;
        NativeArray<float3> vel;
        NativeArray<float> energy;
        NativeArray<float> initialEnergy;
        NativeArray<float> distance;
        NativeArray<byte> rayFalloff;
        NativeArray<float> charge;
        NativeArray<float> age;
        NativeArray<float> life;
        NativeArray<byte> dead;

        NativeArray<RaycastCommand> commands;
        NativeArray<RaycastHit> results;

        readonly LayerMask collisionMask;
        float simTime;

        public int AbsorbedTotal { get; private set; }
        public int ExpiredTotal { get; private set; }
        public int SpawnedTotal { get; private set; }

        public const float MagnetFalloff = 0.6f;
        public const float RayHalfDistance = 4.0f;
        public const float MinSpeed = 0.05f;
        public const float MaxSpeed = 100f;

        public readonly struct MagnetZone
        {
            public readonly Collider Bounds;
            public readonly Vector3 Field;
            public MagnetZone(Collider bounds, Vector3 field) { Bounds = bounds; Field = field; }
        }

        public readonly struct ModeratorZone
        {
            public readonly Collider Bounds;
            public readonly float Drag;
            public ModeratorZone(Collider bounds, float drag) { Bounds = bounds; Drag = drag; }
        }

        public readonly struct AbsorberZone
        {
            public readonly Transform Transform;
            public readonly Vector3 LocalCenter;
            public readonly Vector3 LocalHalfExtents;
            public readonly float MuRho;
            public AbsorberZone(Transform t, Vector3 localCenter, Vector3 localHalfExtents, float muRho)
            {
                Transform = t; LocalCenter = localCenter; LocalHalfExtents = localHalfExtents; MuRho = muRho;
            }
        }

        public readonly struct DosimeterZone
        {
            public readonly Vector3 Center;
            public readonly float Radius;
            public readonly Action<float> OnHit;
            public DosimeterZone(Vector3 center, float radius, Action<float> onHit)
            {
                Center = center; Radius = radius; OnHit = onHit;
            }
        }

        struct MagnetData
        {
            public float4x4 WorldToLocalNoScale;
            public float3 ScaledCenter;
            public float3 ScaledHalfExtents;
            public float3 Field;
        }

        struct ModeratorData
        {
            public float4x4 WorldToLocalNoScale;
            public float3 ScaledCenter;
            public float3 ScaledHalfExtents;
            public float Drag;
        }

        struct AbsorberData
        {
            public float4x4 WorldToLocal;
            public float3 LocalCenter;
            public float3 LocalHalfExtents;
            public float MuRho;
        }

        struct DosimeterData
        {
            public float3 Center;
            public float RadiusSq;
        }

        struct DosimeterHit
        {
            public int Index;
            public float Energy;
        }

        NativeList<MagnetData> magnets;
        NativeList<ModeratorData> moderators;
        NativeList<AbsorberData> absorbers;
        NativeList<DosimeterData> dosimeters;
        readonly List<Action<float>> dosimeterCallbacks = new List<Action<float>>(64);

        NativeQueue<DosimeterHit> hitQueue;
        NativeQueue<int> solidHitQueue;
        NativeArray<int> counters; // [0] = absorbed, [1] = expired

        public ParticleCore(int capacity, LayerMask mask)
        {
            Capacity = Mathf.Max(64, capacity);
            collisionMask = mask;
            pos = new NativeArray<float3>(Capacity, Allocator.Persistent);
            vel = new NativeArray<float3>(Capacity, Allocator.Persistent);
            energy = new NativeArray<float>(Capacity, Allocator.Persistent);
            initialEnergy = new NativeArray<float>(Capacity, Allocator.Persistent);
            distance = new NativeArray<float>(Capacity, Allocator.Persistent);
            rayFalloff = new NativeArray<byte>(Capacity, Allocator.Persistent);
            charge = new NativeArray<float>(Capacity, Allocator.Persistent);
            age = new NativeArray<float>(Capacity, Allocator.Persistent);
            life = new NativeArray<float>(Capacity, Allocator.Persistent);
            dead = new NativeArray<byte>(Capacity, Allocator.Persistent);
            commands = new NativeArray<RaycastCommand>(Capacity, Allocator.Persistent);
            results = new NativeArray<RaycastHit>(Capacity, Allocator.Persistent);

            magnets = new NativeList<MagnetData>(8, Allocator.Persistent);
            moderators = new NativeList<ModeratorData>(8, Allocator.Persistent);
            absorbers = new NativeList<AbsorberData>(16, Allocator.Persistent);
            dosimeters = new NativeList<DosimeterData>(64, Allocator.Persistent);

            hitQueue = new NativeQueue<DosimeterHit>(Allocator.Persistent);
            solidHitQueue = new NativeQueue<int>(Allocator.Persistent);
            counters = new NativeArray<int>(2, Allocator.Persistent);
        }

        public void Dispose()
        {
            if (pos.IsCreated) pos.Dispose();
            if (vel.IsCreated) vel.Dispose();
            if (energy.IsCreated) energy.Dispose();
            if (initialEnergy.IsCreated) initialEnergy.Dispose();
            if (distance.IsCreated) distance.Dispose();
            if (rayFalloff.IsCreated) rayFalloff.Dispose();
            if (charge.IsCreated) charge.Dispose();
            if (age.IsCreated) age.Dispose();
            if (life.IsCreated) life.Dispose();
            if (dead.IsCreated) dead.Dispose();
            if (commands.IsCreated) commands.Dispose();
            if (results.IsCreated) results.Dispose();
            if (magnets.IsCreated) magnets.Dispose();
            if (moderators.IsCreated) moderators.Dispose();
            if (absorbers.IsCreated) absorbers.Dispose();
            if (dosimeters.IsCreated) dosimeters.Dispose();
            if (hitQueue.IsCreated) hitQueue.Dispose();
            if (solidHitQueue.IsCreated) solidHitQueue.Dispose();
            if (counters.IsCreated) counters.Dispose();
        }

        public float SimTime => simTime;
        public Vector3 GetPosition(int i) => pos[i];
        public Vector3 GetVelocity(int i) => vel[i];
        public float GetEnergy(int i) => energy[i];
        public float GetCharge(int i) => charge[i];
        public float GetAge(int i) => age[i];
        public float GetLife(int i) => life[i];
        public void SetPosition(int i, Vector3 p) => pos[i] = p;
        public void SetVelocity(int i, Vector3 v) => vel[i] = v;

        public void ClearZones()
        {
            magnets.Clear();
            moderators.Clear();
            absorbers.Clear();
            dosimeters.Clear();
            dosimeterCallbacks.Clear();
        }

        static void BuildScaledObb(Collider col, out float4x4 w2lNoScale, out float3 scaledCenter, out float3 scaledHalf)
        {
            Transform t = col.transform;
            Vector3 lossy = t.lossyScale;
            Vector3 absScale = new Vector3(Mathf.Abs(lossy.x), Mathf.Abs(lossy.y), Mathf.Abs(lossy.z));
            Matrix4x4 tr = Matrix4x4.TRS(t.position, t.rotation, Vector3.one).inverse;
            w2lNoScale = tr;

            if (col is BoxCollider box)
            {
                scaledCenter = Vector3.Scale(box.center, absScale);
                scaledHalf = Vector3.Scale(box.size * 0.5f, absScale);
            }
            else
            {
                Bounds b = col.bounds;
                scaledCenter = tr.MultiplyPoint3x4(b.center);
                scaledHalf = b.extents;
            }
        }

        public void AddMagnet(in MagnetZone z)
        {
            if (z.Bounds == null) return;
            BuildScaledObb(z.Bounds, out var w2l, out var c, out var h);
            magnets.Add(new MagnetData
            {
                WorldToLocalNoScale = w2l,
                ScaledCenter = c,
                ScaledHalfExtents = h,
                Field = z.Field
            });
        }

        public void AddModerator(in ModeratorZone z)
        {
            if (z.Bounds == null) return;
            BuildScaledObb(z.Bounds, out var w2l, out var c, out var h);
            moderators.Add(new ModeratorData
            {
                WorldToLocalNoScale = w2l,
                ScaledCenter = c,
                ScaledHalfExtents = h,
                Drag = z.Drag
            });
        }

        public void AddAbsorber(in AbsorberZone z)
        {
            if (z.Transform == null || z.MuRho <= 0f) return;
            absorbers.Add(new AbsorberData
            {
                WorldToLocal = z.Transform.worldToLocalMatrix,
                LocalCenter = z.LocalCenter,
                LocalHalfExtents = z.LocalHalfExtents,
                MuRho = z.MuRho
            });
        }

        public void AddDosimeter(in DosimeterZone z)
        {
            dosimeters.Add(new DosimeterData
            {
                Center = z.Center,
                RadiusSq = z.Radius * z.Radius
            });
            dosimeterCallbacks.Add(z.OnHit);
        }

        public bool Spawn(Vector3 position, Vector3 velocity, float speed, float particleEnergy,
            float lifeSeconds, float particleCharge, bool inverseSquareEnergy = false)
        {
            if (Count >= Capacity) return false;
            int i = Count++;
            pos[i] = position;
            vel[i] = velocity.sqrMagnitude > 1e-8f ? velocity.normalized * speed : Vector3.forward * speed;
            float e = Mathf.Max(0f, particleEnergy);
            energy[i] = e;
            initialEnergy[i] = e;
            distance[i] = 0f;
            rayFalloff[i] = (byte)(inverseSquareEnergy ? 1 : 0);
            charge[i] = particleCharge;
            age[i] = 0f;
            life[i] = Mathf.Max(0.05f, lifeSeconds);
            dead[i] = 0;
            SpawnedTotal++;
            return true;
        }

        void CopyParticle(int from, int to)
        {
            pos[to] = pos[from];
            vel[to] = vel[from];
            energy[to] = energy[from];
            initialEnergy[to] = initialEnergy[from];
            distance[to] = distance[from];
            rayFalloff[to] = rayFalloff[from];
            charge[to] = charge[from];
            age[to] = age[from];
            life[to] = life[from];
            dead[to] = dead[from];
        }

        [BurstCompile]
        struct PrepareStepJob : IJobParallelFor
        {
            public float Dt;
            public QueryParameters Query;
            [ReadOnly] public NativeArray<MagnetData> Magnets;
            [ReadOnly] public NativeArray<ModeratorData> Moderators;

            public NativeArray<float3> Pos;
            public NativeArray<float3> Vel;
            public NativeArray<float> Charge;
            public NativeArray<float> Age;
            [ReadOnly] public NativeArray<float> Life;
            public NativeArray<byte> Dead;
            [WriteOnly] public NativeArray<RaycastCommand> Commands;

            public void Execute(int i)
            {
                Dead[i] = 0;
                float a = Age[i] + Dt;
                Age[i] = a;
                float3 p = Pos[i];

                if (a > Life[i])
                {
                    Dead[i] = 1;
                    Commands[i] = new RaycastCommand(p, new Vector3(0f, 0f, 1f), Query, 0f);
                    return;
                }

                float3 v = Vel[i];

                for (int m = 0; m < Moderators.Length; m++)
                {
                    var mod = Moderators[m];
                    float3 lp = math.transform(mod.WorldToLocalNoScale, p) - mod.ScaledCenter;
                    if (math.all(math.abs(lp) <= mod.ScaledHalfExtents))
                        v *= math.exp(-mod.Drag * Dt);
                }

                float speedSq = math.lengthsq(v);
                if (!math.all(math.isfinite(v)) || !math.all(math.isfinite(p)) || speedSq < MinSpeed * MinSpeed)
                {
                    Dead[i] = 2;
                    Commands[i] = new RaycastCommand(p, new Vector3(0f, 0f, 1f), Query, 0f);
                    return;
                }

                float speed = math.sqrt(speedSq);
                if (speed > MaxSpeed)
                {
                    v *= (MaxSpeed / speed);
                    speed = MaxSpeed;
                }

                float q = Charge[i];
                if (Magnets.Length > 0 && q != 0f)
                {
                    float3 B = SampleFieldBurst(p, Magnets);
                    float bSq = math.lengthsq(B);
                    if (bSq > 1e-12f)
                    {
                        float bMag = math.sqrt(bSq);
                        float angle = -q * bMag * Dt;
                        quaternion rot = quaternion.AxisAngle(B / bMag, angle);
                        v = math.mul(rot, v);
                    }
                }

                Vel[i] = v;
                Commands[i] = new RaycastCommand(p, v / speed, Query, speed * Dt);
            }
        }

        [BurstCompile]
        struct PostStepJob : IJobParallelFor
        {
            public float Dt;
            public uint SeedBase;
            [ReadOnly] public NativeArray<AbsorberData> Absorbers;
            [ReadOnly] public NativeArray<DosimeterData> Dosimeters;
            [ReadOnly] public NativeArray<RaycastHit> Results;

            public NativeArray<float3> Pos;
            [ReadOnly] public NativeArray<float3> Vel;
            public NativeArray<float> Energy;
            [ReadOnly] public NativeArray<float> InitialEnergy;
            public NativeArray<float> Distance;
            [ReadOnly] public NativeArray<byte> RayFalloff;
            [ReadOnly] public NativeArray<float> Age;
            public NativeArray<byte> Dead;

            public NativeQueue<DosimeterHit>.ParallelWriter HitQueue;
            public NativeQueue<int>.ParallelWriter SolidHitQueue;

            public void Execute(int i)
            {
                if (Dead[i] != 0) return;

                float3 p0 = Pos[i];
                float3 v = Vel[i];
                float speed = math.length(v);
                float3 dir = v / speed;
                float dist = speed * Dt;

                RaycastHit hit = Results[i];
                bool hasSolidHit = math.lengthsq((float3)hit.normal) >= 0.5f;
                float3 p1 = hasSolidHit ? (float3)hit.point : (p0 + dir * dist);

                if (Absorbers.Length > 0)
                {
                    var rng = new Unity.Mathematics.Random(SeedBase ^ ((uint)i * 747796405u + 2891336453u));
                    for (int a = 0; a < Absorbers.Length; a++)
                    {
                        var az = Absorbers[a];
                        float chord = SegmentBoxChordBurst(p0, p1, az);
                        if (chord > 0f && rng.NextFloat() >= math.exp(-az.MuRho * chord))
                        {
                            Dead[i] = 2;
                            return;
                        }
                    }
                }

                float traveled = math.distance(p0, p1);
                float newDist = Distance[i] + traveled;
                Distance[i] = newDist;
                float e = Energy[i];
                if (RayFalloff[i] != 0)
                {
                    float dNorm = newDist / RayHalfDistance;
                    e = InitialEnergy[i] / (1f + dNorm * dNorm);
                    Energy[i] = e;
                }

                bool justSpawned = Age[i] <= Dt * 1.01f;
                for (int d = 0; d < Dosimeters.Length; d++)
                {
                    var dz = Dosimeters[d];
                    if (justSpawned || math.lengthsq(p0 - dz.Center) > dz.RadiusSq)
                    {
                        if (SegmentPointDistSqBurst(p0, p1, dz.Center) <= dz.RadiusSq)
                            HitQueue.Enqueue(new DosimeterHit { Index = d, Energy = e });
                    }
                }

                if (hasSolidHit)
                    SolidHitQueue.Enqueue(i);
                else
                    Pos[i] = p1;
            }
        }

        [BurstCompile]
        struct BuildRenderJob : IJobParallelFor
        {
            public float BaseSize;
            [ReadOnly] public NativeArray<float3> Pos;
            [ReadOnly] public NativeArray<float> Energy;
            [ReadOnly] public NativeArray<float> Charge;
            [ReadOnly] public NativeArray<float> Age;
            [ReadOnly] public NativeArray<float> Life;

            [WriteOnly] public NativeArray<Matrix4x4> Matrices;
            [WriteOnly] public NativeArray<Vector4> Colors;

            public void Execute(int i)
            {
                float e = Energy[i];
                float lifeFrac = math.saturate(Age[i] / math.max(1e-3f, Life[i]));
                float fade = math.saturate(lifeFrac * 12f) * (1f - lifeFrac * lifeFrac);
                float scale = BaseSize * math.clamp(0.6f + e * 0.4f, 0.4f, 2.5f) * (0.5f + 0.5f * fade);

                float3 p = Pos[i];
                Matrices[i] = new Matrix4x4(
                    new Vector4(scale, 0f, 0f, 0f),
                    new Vector4(0f, scale, 0f, 0f),
                    new Vector4(0f, 0f, scale, 0f),
                    new Vector4(p.x, p.y, p.z, 1f));

                float t = math.saturate(e * 0.5f);
                float q = Charge[i];
                float3 rgb = q > 0f ? new float3(1f, 0.55f - 0.3f * t, 0.15f)
                           : q < 0f ? new float3(0.3f, 0.6f, 1f)
                                    : new float3(0.6f + 0.4f * t, 1f, 0.45f);
                Colors[i] = new Vector4(rgb.x, rgb.y, rgb.z, fade);
            }
        }

        public JobHandle ScheduleRenderBuild(float baseSize, NativeArray<Matrix4x4> outMatrices, NativeArray<Vector4> outColors)
        {
            if (Count == 0) return default;
            var job = new BuildRenderJob
            {
                BaseSize = baseSize,
                Pos = pos,
                Energy = energy,
                Charge = charge,
                Age = age,
                Life = life,
                Matrices = outMatrices,
                Colors = outColors
            };
            return job.Schedule(Count, 128);
        }

        public void Step(float dt, Dictionary<Collider, IRadiationTarget> targets)
        {
            simTime += dt;
            int n = Count;
            if (n == 0) return;

            var query = new QueryParameters(collisionMask, false, QueryTriggerInteraction.Ignore, false);

            var prepJob = new PrepareStepJob
            {
                Dt = dt,
                Query = query,
                Magnets = magnets.AsArray(),
                Moderators = moderators.AsArray(),
                Pos = pos,
                Vel = vel,
                Charge = charge,
                Age = age,
                Life = life,
                Dead = dead,
                Commands = commands
            };
            JobHandle prepHandle = prepJob.Schedule(n, 64);

            JobHandle rayHandle = RaycastCommand.ScheduleBatch(
                commands.GetSubArray(0, n), results.GetSubArray(0, n), 64, 1, prepHandle);

            hitQueue.Clear();
            solidHitQueue.Clear();
            uint seed = (uint)(simTime * 100000f) + (uint)SpawnedTotal + 1u;

            var postJob = new PostStepJob
            {
                Dt = dt,
                SeedBase = seed,
                Absorbers = absorbers.AsArray(),
                Dosimeters = dosimeters.AsArray(),
                Results = results,
                Pos = pos,
                Vel = vel,
                Energy = energy,
                InitialEnergy = initialEnergy,
                Distance = distance,
                RayFalloff = rayFalloff,
                Age = age,
                Dead = dead,
                HitQueue = hitQueue.AsParallelWriter(),
                SolidHitQueue = solidHitQueue.AsParallelWriter()
            };
            JobHandle postHandle = postJob.Schedule(n, 64, rayHandle);
            postHandle.Complete();

            while (hitQueue.TryDequeue(out var dh))
            {
                if (dh.Index >= 0 && dh.Index < dosimeterCallbacks.Count)
                    dosimeterCallbacks[dh.Index]?.Invoke(dh.Energy);
            }

            while (solidHitQueue.TryDequeue(out int i))
            {
                RaycastHit hit = results[i];
                Collider col = hit.collider;
                if (col != null && targets != null && targets.TryGetValue(col, out IRadiationTarget t) && t != null)
                {
                    float3 p0 = pos[i];
                    bool killed = t.OnParticleHit(this, i, hit);
                    if (killed)
                        dead[i] = 2;
                    else if (math.lengthsq(pos[i] - p0) < 1e-12f)
                    {
                        float3 dir = math.normalize(vel[i]);
                        pos[i] = (float3)hit.point + dir * 1e-3f;
                    }
                }
                else
                {
                    dead[i] = 2;
                }
            }

            for (int i = 0; i < Count;)
            {
                byte d = dead[i];
                if (d != 0)
                {
                    if (d == 1) ExpiredTotal++;
                    else AbsorbedTotal++;
                    int last = --Count;
                    if (i != last) CopyParticle(last, i);
                }
                else i++;
            }
        }

        public Vector3 SampleMagneticField(Vector3 p) => SampleFieldBurst(p, magnets.AsArray());

        static float3 SampleFieldBurst(float3 p, NativeArray<MagnetData> mags)
        {
            float3 B = float3.zero;
            for (int m = 0; m < mags.Length; m++)
            {
                var z = mags[m];
                float3 lp = math.transform(z.WorldToLocalNoScale, p) - z.ScaledCenter;
                float3 d = math.max(math.abs(lp) - z.ScaledHalfExtents, 0f);
                float dist = math.length(d);
                float falloff = math.saturate(1f - dist / MagnetFalloff);
                if (falloff > 0f) B += z.Field * falloff;
            }
            return B;
        }

        static float SegmentBoxChordBurst(float3 p0, float3 p1, in AbsorberData z)
        {
            float3 a = math.transform(z.WorldToLocal, p0) - z.LocalCenter;
            float3 b = math.transform(z.WorldToLocal, p1) - z.LocalCenter;
            float3 d = b - a;
            float3 h = z.LocalHalfExtents;

            float tMin = 0f, tMax = 1f;
            if (!ClipAxis(a.x, d.x, h.x, ref tMin, ref tMax)) return 0f;
            if (!ClipAxis(a.y, d.y, h.y, ref tMin, ref tMax)) return 0f;
            if (!ClipAxis(a.z, d.z, h.z, ref tMin, ref tMax)) return 0f;
            if (tMax <= tMin) return 0f;
            return (tMax - tMin) * math.distance(p0, p1);
        }

        static bool ClipAxis(float origin, float dir, float half, ref float tMin, ref float tMax)
        {
            if (math.abs(dir) < 1e-7f)
                return origin >= -half && origin <= half;

            float inv = 1f / dir;
            float t1 = (-half - origin) * inv;
            float t2 = (half - origin) * inv;
            if (t1 > t2) (t1, t2) = (t2, t1);
            if (t1 > tMin) tMin = t1;
            if (t2 < tMax) tMax = t2;
            return tMin <= tMax;
        }

        static float SegmentPointDistSqBurst(float3 a, float3 b, float3 p)
        {
            float3 ab = b - a;
            float lenSq = math.lengthsq(ab);
            if (lenSq < 1e-12f) return math.lengthsq(p - a);
            float t = math.saturate(math.dot(p - a, ab) / lenSq);
            float3 closest = a + ab * t;
            return math.lengthsq(p - closest);
        }
    }
}

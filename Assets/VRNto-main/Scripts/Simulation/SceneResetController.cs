using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class SceneResetController : MonoBehaviour
    {
        [SerializeField] Camera demoCamera;
        [SerializeField, Min(1f)] float cameraFov = 60f;

        struct TransformSnapshot
        {
            public Transform t;
            public Vector3 pos;
            public Quaternion rot;
            public Vector3 scale;
            public Transform parent;
        }

        struct AbsorberSnap { public RadiationAbsorber c; public float density, mu; }
        struct MagnetSnap { public RadiationMagnet c; public float strength; public Vector3 dir; public bool enabled; }
        struct ModeratorSnap { public RadiationModerator c; public float drag; }
        struct ReflectorSnap { public RadiationReflector c; public float refl; }
        struct EmitterSnap
        {
            public RadiationEmitter c;
            public bool emitting;
            public EmissionMode mode;
            public float angle, rate, speed, energy, life;
            public ParticleCharge charge;
            public Transform aim;
        }
        struct FieldSnap { public DosimeterField c; public int count; public float radius, spacing, height; }

        TransformSnapshot[] snapshots;
        AbsorberSnap[] absorbers;
        MagnetSnap[] magnets;
        ModeratorSnap[] moderators;
        ReflectorSnap[] reflectors;
        EmitterSnap[] emitters;
        FieldSnap[] fields;
        Vector3 camPos;
        Quaternion camRot;
        bool captured;

        void OnEnable()
        {
            SimulationEvents.SceneBuilt += OnSceneBuilt;
            SimulationEvents.ResetSceneRequested += ResetScene;
        }

        void OnDisable()
        {
            SimulationEvents.SceneBuilt -= OnSceneBuilt;
            SimulationEvents.ResetSceneRequested -= ResetScene;
        }

        void Start()
        {
            if (demoCamera == null) demoCamera = Camera.main;
            if (!captured) CaptureScene();
        }

        void OnSceneBuilt(int _) => CaptureScene();

        public void CaptureScene()
        {
            if (demoCamera == null) demoCamera = Camera.main;
            var roots = gameObject.scene.GetRootGameObjects();
            var list = new List<TransformSnapshot>();
            foreach (var go in roots)
            {
                if (go == gameObject) continue;
                SnapshotRecursive(go.transform, list);
            }
            snapshots = list.ToArray();

            var abs = new List<AbsorberSnap>();
            foreach (var a in FindObjectsByType<RadiationAbsorber>())
                abs.Add(new AbsorberSnap { c = a, density = a.Density, mu = a.LinearAttenuationMu });
            absorbers = abs.ToArray();

            var mags = new List<MagnetSnap>();
            foreach (var m in FindObjectsByType<RadiationMagnet>())
                mags.Add(new MagnetSnap { c = m, strength = m.FieldStrength, dir = m.FieldDirection, enabled = m.FieldEnabled });
            magnets = mags.ToArray();

            var mods = new List<ModeratorSnap>();
            foreach (var m in FindObjectsByType<RadiationModerator>())
                mods.Add(new ModeratorSnap { c = m, drag = m.DragCoefficient });
            moderators = mods.ToArray();

            var refls = new List<ReflectorSnap>();
            foreach (var r in FindObjectsByType<RadiationReflector>())
                refls.Add(new ReflectorSnap { c = r, refl = r.Reflectivity });
            reflectors = refls.ToArray();

            var ems = new List<EmitterSnap>();
            foreach (var e in FindObjectsByType<RadiationEmitter>())
                ems.Add(new EmitterSnap
                {
                    c = e, emitting = e.Emitting, mode = e.Mode, angle = e.ConeHalfAngleDeg,
                    rate = e.ParticlesPerSecond, speed = e.ParticleSpeed, energy = e.ParticleEnergy,
                    life = e.MeanLifetime, charge = e.Charge, aim = e.AimTarget
                });
            emitters = ems.ToArray();

            var flds = new List<FieldSnap>();
            foreach (var f in FindObjectsByType<DosimeterField>())
                flds.Add(new FieldSnap { c = f, count = f.Count, radius = f.SphereRadius, spacing = f.Spacing, height = f.Height });
            fields = flds.ToArray();

            if (demoCamera != null)
            {
                camPos = demoCamera.transform.position;
                camRot = demoCamera.transform.rotation;
                cameraFov = demoCamera.fieldOfView;
            }
            captured = true;
        }

        void SnapshotRecursive(Transform t, List<TransformSnapshot> list)
        {
            if (t.GetComponent<DoseIndicator>() != null) return;
            list.Add(new TransformSnapshot
            {
                t = t, pos = t.position, rot = t.rotation, scale = t.localScale, parent = t.parent
            });
            for (int i = 0; i < t.childCount; i++)
                SnapshotRecursive(t.GetChild(i), list);
        }

        public void ResetCamera()
        {
            if (demoCamera == null) return;
            demoCamera.transform.position = camPos;
            demoCamera.transform.rotation = camRot;
            demoCamera.fieldOfView = cameraFov;
        }

        public void ResetScene()
        {
            FindAnyObjectByType<SelectionController>()?.Select(null);

            foreach (var ro in FindObjectsByType<RadiationObject>())
            {
                if (ro != null && ro.RuntimeSpawned)
                    Destroy(ro.gameObject);
            }

            SimulationLocator.Current?.ResetSimulation();

            if (snapshots != null)
            {
                foreach (var s in snapshots)
                {
                    if (s.t == null) continue;
                    s.t.SetParent(s.parent, true);
                    s.t.position = s.pos;
                    s.t.rotation = s.rot;
                    s.t.localScale = s.scale;
                }
            }

            if (absorbers != null) foreach (var a in absorbers) if (a.c != null) { a.c.Density = a.density; a.c.LinearAttenuationMu = a.mu; }
            if (magnets != null) foreach (var m in magnets) if (m.c != null) { m.c.FieldStrength = m.strength; m.c.FieldDirection = m.dir; m.c.FieldEnabled = m.enabled; }
            if (moderators != null) foreach (var m in moderators) if (m.c != null) m.c.SetDrag(m.drag);
            if (reflectors != null) foreach (var r in reflectors) if (r.c != null) r.c.Reflectivity = r.refl;
            if (emitters != null)
            {
                foreach (var e in emitters)
                {
                    if (e.c == null) continue;
                    e.c.Emitting = e.emitting; e.c.Mode = e.mode; e.c.ConeHalfAngleDeg = e.angle;
                    e.c.ParticlesPerSecond = e.rate; e.c.ParticleSpeed = e.speed; e.c.ParticleEnergy = e.energy;
                    e.c.MeanLifetime = e.life; e.c.Charge = e.charge; e.c.AimTarget = e.aim;
                }
            }
            if (fields != null)
            {
                foreach (var f in fields)
                {
                    if (f.c == null) continue;
                    f.c.Configure(f.count, f.radius, f.spacing, f.height, new Vector2(12f, 12f));
                    f.c.ResetDoses();
                }
            }

            foreach (var d in FindObjectsByType<RadiationDosimeter>()) d.ResetDose();
            foreach (var s in FindObjectsByType<RadiationSecondarySource>()) s.ResetSource();
            ResetCamera();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.H)) ResetScene();
        }
    }
}

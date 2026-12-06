using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class RadiationEmitter : MonoBehaviour, IPrimaryEmitter
    {
        [Header("Flow shape")]
        [SerializeField] EmissionMode mode = EmissionMode.Cone;
        [SerializeField, Range(1f, 60f)] float coneHalfAngleDeg = 15f;
        [SerializeField, Range(0f, 5f)] float rayDivergenceDeg = 0.3f;

        [Header("Intensity")]
        [SerializeField] bool emitting = true;
        [SerializeField, Min(0f)] float particlesPerSecond = 300f;
        [SerializeField, Min(0.01f)] float particleSpeed = 5f;
        [SerializeField, Min(0f)] float particleEnergy = 1f;
        [SerializeField, Min(0.1f)] float meanLifetime = 6f;
        [SerializeField] ParticleCharge charge = ParticleCharge.Positive;
        [SerializeField] Transform aimTarget;
        [SerializeField, Min(0f)] float muzzleOffset = 0.85f;

        const float MaxRate = 3000f;
        const float MaxSpeed = 25f;

        public string DisplayName => $"Излучатель ({name})";
        public EmissionMode Mode { get => mode; set => mode = value; }
        public float ConeHalfAngleDeg { get => coneHalfAngleDeg; set => coneHalfAngleDeg = float.IsFinite(value) ? Mathf.Clamp(value, 1f, 60f) : 15f; }
        public bool Emitting { get => emitting; set => emitting = value; }
        public ParticleCharge Charge { get => charge; set => charge = value; }
        public float MuzzleOffset { get => muzzleOffset; set => muzzleOffset = Mathf.Max(0f, value); }

        public float ParticlesPerSecond
        {
            get => particlesPerSecond;
            set => particlesPerSecond = float.IsFinite(value) ? Mathf.Clamp(value, 0f, MaxRate) : 0f;
        }
        public float ParticleSpeed
        {
            get => particleSpeed;
            set => particleSpeed = float.IsFinite(value) ? Mathf.Clamp(value, 0.1f, MaxSpeed) : 1f;
        }
        public float ParticleEnergy
        {
            get => particleEnergy;
            set => particleEnergy = float.IsFinite(value) ? Mathf.Clamp(value, 0f, 10f) : 0f;
        }
        public float MeanLifetime
        {
            get => meanLifetime;
            set => meanLifetime = float.IsFinite(value) ? Mathf.Clamp(value, 0.2f, 60f) : 6f;
        }
        public Transform AimTarget { get => aimTarget; set => aimTarget = value; }

        public Vector3 BeamDirection => aimTarget != null && (aimTarget.position - transform.position).sqrMagnitude > 1e-6f
            ? (aimTarget.position - transform.position).normalized
            : transform.forward;

        public float NormalizedPower => emitting ? Mathf.Clamp01(particlesPerSecond / 1500f) : 0f;

        float accumulator;
        RadiationManager registeredTo;
        LineRenderer aimLine;
        Material aimLineMat;

        static Mesh customCoreSphere;

        void Awake()
        {
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.sharedMesh.name == "Sphere")
                {
                    if (customCoreSphere == null)
                        customCoreSphere = ProceduralMeshes.CreateSphere(0.5f, 16, 12, "CustomCoreSphere");
                    mf.sharedMesh = customCoreSphere;
                }
            }

            if (Application.isPlaying)
            {
                aimLine = gameObject.AddComponent<LineRenderer>();
                aimLine.positionCount = 2;
                aimLine.useWorldSpace = true;
                aimLine.startWidth = 0.045f;
                aimLine.endWidth = 0.015f;
                aimLine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                aimLine.receiveShadows = false;
                aimLineMat = MaterialLibrary.NewZone(new Color(0.95f, 0.78f, 0.35f, 0.55f));
                aimLine.sharedMaterial = aimLineMat;
                aimLine.enabled = false;
            }
        }

        void LateUpdate()
        {
            if (aimLine == null) return;
            bool show = emitting && mode != EmissionMode.Isotropic && aimTarget != null;
            aimLine.enabled = show;
            if (show)
            {
                aimLine.SetPosition(0, transform.position + BeamDirection * muzzleOffset);
                aimLine.SetPosition(1, aimTarget.position);
            }
        }

        void OnDestroy()
        {
            if (aimLineMat != null) { Destroy(aimLineMat); aimLineMat = null; }
        }

        void OnEnable()
        {
            TryRegister();
            if (SimulationEvents.PrimaryEmitter == null)
                SimulationEvents.PrimaryEmitter = this;
        }
        void Start() => TryRegister();

        void TryRegister()
        {
            if (registeredTo != null) return;
            registeredTo = RadiationManager.FindAlive();
            registeredTo?.RegisterSource(this);
        }

        void OnDisable()
        {
            if (registeredTo != null) registeredTo.UnregisterSource(this);
            registeredTo = null;
            if (ReferenceEquals(SimulationEvents.PrimaryEmitter, this))
                SimulationEvents.PrimaryEmitter = null;
        }

        public void Emit(ParticleCore core, float dt)
        {
            if (!emitting) return;
            accumulator += particlesPerSecond * dt;
            int n = (int)accumulator;
            accumulator -= n;
            if (n <= 0) return;

            Vector3 origin = transform.position;
            Vector3 dir = BeamDirection;
            float halfAngle = coneHalfAngleDeg * Mathf.Deg2Rad;
            float rayAngle = Mathf.Max(0.0001f, rayDivergenceDeg * Mathf.Deg2Rad);
            bool rayInvSq = mode == EmissionMode.Ray;

            for (int i = 0; i < n; i++)
            {
                Vector3 d;
                switch (mode)
                {
                    case EmissionMode.Isotropic: d = EmissionMath.RandomDirectionSphere(); break;
                    case EmissionMode.Ray: d = EmissionMath.RandomInCone(dir, rayAngle); break;
                    default: d = EmissionMath.RandomInCone(dir, halfAngle); break;
                }
                core.Spawn(origin + d * muzzleOffset, d, particleSpeed, particleEnergy,
                    EmissionMath.SampleLifetime(meanLifetime), EmissionMath.SampleCharge(charge), rayInvSq);
            }
        }

        float Yaw
        {
            get
            {
                Vector3 d = BeamDirection;
                return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            }
            set => ApplyAngles(value, Pitch);
        }

        float Pitch
        {
            get
            {
                Vector3 d = BeamDirection;
                return Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg;
            }
            set => ApplyAngles(Yaw, Mathf.Clamp(value, -60f, 60f));
        }

        void ApplyAngles(float yawDeg, float pitchDeg)
        {
            Quaternion q = Quaternion.Euler(-pitchDeg, yawDeg, 0f);
            Vector3 dir = q * Vector3.forward;
            transform.rotation = q;
            if (aimTarget != null)
            {
                float dist = Mathf.Max(1.5f, Vector3.Distance(transform.position, aimTarget.position));
                aimTarget.position = transform.position + dir * dist;
            }
        }

        public void CollectProperties(List<EditableProperty> props)
        {
            props.Add(EditableProperty.Toggle("Излучение вкл.", () => emitting ? 1f : 0f, v => emitting = v > 0.5f));
            props.Add(EditableProperty.Choice("Форма потока", new[] { "Сфера", "Конус", "Луч" },
                () => (int)mode, v => mode = (EmissionMode)Mathf.RoundToInt(v)));
            if (mode == EmissionMode.Cone)
                props.Add(EditableProperty.Slider("Полуугол конуса (°)", 1f, 60f, () => ConeHalfAngleDeg, v => ConeHalfAngleDeg = v));
            props.Add(EditableProperty.Slider("Интенсивность (част/с)", 0f, MaxRate, () => ParticlesPerSecond, v => ParticlesPerSecond = v));
            props.Add(EditableProperty.Slider("Скорость частиц", 0.5f, 20f, () => ParticleSpeed, v => ParticleSpeed = v));
            props.Add(EditableProperty.Slider("Энергия", 0f, 5f, () => ParticleEnergy, v => ParticleEnergy = v));
            props.Add(EditableProperty.Slider("Среднее время жизни τ (с)", 0.2f, 20f, () => MeanLifetime, v => MeanLifetime = v));
            props.Add(EditableProperty.Choice("Заряд", new[] { "+", "−", "0", "Смесь" },
                () => (int)charge, v => charge = (ParticleCharge)Mathf.RoundToInt(v)));
            if (mode != EmissionMode.Isotropic)
            {
                props.Add(EditableProperty.Slider("Азимут луча (°)", -180f, 180f, () => Yaw, v => Yaw = v));
                props.Add(EditableProperty.Slider("Наклон луча (°)", -60f, 60f, () => Pitch, v => Pitch = v));
            }
        }
    }
}

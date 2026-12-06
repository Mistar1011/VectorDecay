using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class RadiationSecondarySource : RadiationObject, IRadiationSource, IDoseReadout
    {
        [Header("Activation")]
        [SerializeField, Min(0.01f)] float criticalDose = 60f;
        [SerializeField, Min(0f)] float dosePerHit = 0.1f;
        [SerializeField, Min(0.1f)] float referenceSpeed = 6f;

        [Header("Emission")]
        [SerializeField] EmissionMode mode = EmissionMode.Isotropic;
        [SerializeField, Min(0f)] float particlesPerSecond = 250f;
        [SerializeField, Min(0.01f)] float particleSpeed = 3f;
        [SerializeField, Min(0f)] float particleEnergy = 0.5f;
        [SerializeField, Min(0.1f)] float particleLife = 4f;
        [SerializeField] ParticleCharge charge = ParticleCharge.Neutral;

        [Header("Visuals")]
        [SerializeField] Color idleColor = new Color(0.25f, 0.25f, 0.28f);
        [SerializeField] Color activeColor = new Color(1f, 0.3f, 0.12f);
        [SerializeField, Min(0.05f)] float pulseDuration = 0.8f;
        [SerializeField, Min(0f)] float pulseMaxRadius = 2.5f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        Renderer bodyRenderer;
        CorePinsController pinsController;
        MaterialPropertyBlock mpb;
        DoseIndicator indicator;
        float dose;
        float emitAccumulator;
        bool activated;
        Collider bodyCollider;

        public override string DisplayName => $"Графитовый стержень ({name})";
        public float Dose => dose;
        public float DoseRate => activated ? particlesPerSecond : 0f;
        public bool Activated => activated;
        public float CriticalDose => criticalDose;
        public float ActivationProgress => Mathf.Clamp01(dose / criticalDose);

        public string ReadoutName => name;
        public float Threshold => criticalDose;
        public Color ReadoutColor => activated ? activeColor : Color.Lerp(Color.yellow, activeColor, ActivationProgress);
        public string Status => activated ? "ИЗЛУЧАЕТ" : $"{ActivationProgress * 100f:F0}%";
        public bool ShowInMonitor => true;

        public EmissionMode Mode { get => mode; set => mode = value; }
        public float ParticlesPerSecond { get => particlesPerSecond; set => particlesPerSecond = float.IsFinite(value) ? Mathf.Clamp(value, 0f, 1500f) : 0f; }
        public float ParticleSpeed { get => particleSpeed; set => particleSpeed = float.IsFinite(value) ? Mathf.Clamp(value, 0.1f, 25f) : 1f; }
        public float ParticleEnergy { get => particleEnergy; set => particleEnergy = float.IsFinite(value) ? Mathf.Clamp(value, 0f, 10f) : 0f; }

        protected override void Awake()
        {
            mpb = new MaterialPropertyBlock();
            pinsController = GetComponentInChildren<CorePinsController>(true);
            var modelTf = transform.Find("SecondaryModel");
            if (modelTf != null) bodyRenderer = modelTf.GetComponent<Renderer>();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<Renderer>();
            bodyCollider = GetComponent<Collider>();
            base.Awake();
            ApplyLook();
        }

        protected override void Start()
        {
            base.Start();
            if (indicator == null) indicator = DoseIndicator.Create(transform, name, 1.4f);
        }

        protected override void OnRegistered(RadiationManager m)
        {
            m.RegisterSource(this);
            m.RegisterReadout(this);
        }

        protected override void OnUnregistered(RadiationManager m)
        {
            m.UnregisterSource(this);
            m.UnregisterReadout(this);
        }

        protected override void OnDestroy()
        {
            if (indicator != null) Destroy(indicator.gameObject);
            base.OnDestroy();
        }

        public void ResetSource()
        {
            dose = 0f;
            activated = false;
            emitAccumulator = 0f;
            if (pinsController != null) pinsController.extendAmount = 0f;
            ApplyLook();
        }

        public override bool OnParticleHit(ParticleCore core, int index, RaycastHit hit)
        {
            float speed = core.GetVelocity(index).magnitude;
            float captureFactor = Mathf.Clamp(referenceSpeed / Mathf.Max(0.05f, speed), 0.5f, 4f);
            dose += dosePerHit * Mathf.Max(0.1f, core.GetEnergy(index)) * captureFactor;

            if (!activated && dose >= criticalDose)
            {
                activated = true;
                ApplyLook();
                SpawnActivationPulse();
                SimulationEvents.RaiseSecondaryActivated(name);
            }
            return true;
        }

        public void Emit(ParticleCore core, float dt)
        {
            if (!activated) return;

            emitAccumulator += particlesPerSecond * dt;
            int n = (int)emitAccumulator;
            emitAccumulator -= n;

            Vector3 origin = bodyCollider != null ? bodyCollider.bounds.center : transform.position;
            Vector3 ext = bodyCollider != null ? bodyCollider.bounds.extents : Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Vector3 dir = EmissionMath.RandomDirectionSphere();
                Vector3 o = origin + new Vector3(0f, (Random.value * 2f - 1f) * ext.y * 0.9f, 0f);
                core.Spawn(o, dir, particleSpeed, particleEnergy,
                    EmissionMath.SampleLifetime(particleLife), EmissionMath.SampleCharge(charge));
            }
        }

        void Update()
        {
            if (pinsController != null)
                pinsController.extendAmount = ActivationProgress;

            if (bodyRenderer != null)
            {
                if (activated)
                {
                    float breathe = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
                    mpb.SetColor(BaseColorId, activeColor * (1.4f * breathe));
                    mpb.SetColor(EmissionId, activeColor * (3f * breathe));
                }
                else
                {
                    mpb.SetColor(BaseColorId, Color.Lerp(Color.white, activeColor, ActivationProgress * 0.5f));
                    mpb.SetColor(EmissionId, activeColor * (ActivationProgress * 0.4f));
                }
                bodyRenderer.SetPropertyBlock(mpb);
            }
            if (indicator != null)
            {
                float t = ActivationProgress;
                indicator.SetValue(t, ReadoutColor, activated ? "АКТИВЕН" : $"{dose:F1} / {criticalDose:F0}");
            }
        }

        void ApplyLook()
        {
            if (bodyRenderer == null) return;
            mpb.SetColor(BaseColorId, activated ? activeColor * 1.4f : Color.white);
            mpb.SetColor(EmissionId, activated ? activeColor * 3f : idleColor * 0.05f);
            bodyRenderer.SetPropertyBlock(mpb);
        }

        void SpawnActivationPulse()
        {
            var pulseGO = new GameObject("ActivationPulse");
            pulseGO.transform.position = bodyCollider != null ? bodyCollider.bounds.center : transform.position;
            pulseGO.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateSphere(1f, 16, 10, "PulseSphere");
            var mr = pulseGO.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialLibrary.NewGlow(activeColor, 6f);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var pulse = pulseGO.AddComponent<ActivationPulse>();
            pulse.maxRadius = pulseMaxRadius;
            pulse.duration = pulseDuration;
        }

        public override void CollectProperties(List<EditableProperty> props)
        {
            props.Add(EditableProperty.Slider("Крит. доза", 1f, 300f, () => criticalDose, v => criticalDose = Mathf.Max(1f, v)));
            props.Add(EditableProperty.Slider("Эмиссия (част/с)", 0f, 1500f, () => ParticlesPerSecond, v => ParticlesPerSecond = v));
            props.Add(EditableProperty.Slider("Скорость эмиссии", 0.1f, 15f, () => ParticleSpeed, v => ParticleSpeed = v));
            props.Add(EditableProperty.Button("Сбросить стержень", ResetSource));
            base.CollectProperties(props);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class RadiationDosimeter : RadiationObject, IDoseReadout
    {
        [SerializeField] Renderer targetRenderer;
        [SerializeField, Min(0.001f)] float dosePerHit = 0.1f;
        [SerializeField, Min(0.01f)] float doseForRed = 10f;
        [SerializeField] Gradient doseGradient;
        [SerializeField] bool logScale = true;
        [SerializeField, Min(0f)] float decayPerSecond = 0f;
        [SerializeField] bool showIndicator = true;
        [SerializeField] bool showInMonitor = true;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ShadowColorId = Shader.PropertyToID("_ShadowMapColor");
        MaterialPropertyBlock mpb;
        SphereCollider sphereCol;
        DoseIndicator indicator;
        float dose;
        float windowAccum;
        float rateTimer;
        float shownT = -1f;
        float lastIndDose = -1f;
        float lastIndRate = -1f;

        public override string DisplayName => $"Дозиметр ({name})";
        public float Dose => dose;
        public float DoseRate { get; private set; }
        public float DoseForRed => doseForRed;
        public float Threshold => doseForRed;
        public string ReadoutName => name;
        public Color ReadoutColor => CurrentColor;
        public string Status => dose >= doseForRed ? "КРИТ." : $"{100f * dose / doseForRed:F0}%";
        public bool ShowInMonitor { get => showInMonitor; set => showInMonitor = value; }
        public bool ShowIndicator { get => showIndicator; set { showIndicator = value; UpdateIndicatorExistence(); } }

        public Vector3 WorldCenter => sphereCol != null ? sphereCol.bounds.center : transform.position;
        public float WorldRadius
        {
            get
            {
                if (sphereCol == null) return 0.3f;
                Vector3 s = transform.lossyScale;
                return sphereCol.radius * Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            }
        }

        public Color CurrentColor => doseGradient.Evaluate(CurrentGradientT());

        public void ResetDose()
        {
            dose = 0f;
            DoseRate = 0f;
            windowAccum = 0f;
            rateTimer = 0f;
            shownT = -1f;
        }

        public void SetDosePerHit(float v) => dosePerHit = Mathf.Max(0.001f, v);
        public void SetThreshold(float v) => doseForRed = Mathf.Max(0.01f, v);

        protected override void Awake()
        {
            mpb = new MaterialPropertyBlock();
            if (targetRenderer == null)
            {
                var rends = GetComponentsInChildren<Renderer>(true);
                foreach (var r in rends)
                {
                    if (r.sharedMaterial != null &&
                        (r.sharedMaterial.name.Contains("Material 1") || r.sharedMaterial.name.Contains("Glow")))
                    {
                        targetRenderer = r;
                        break;
                    }
                }
                if (targetRenderer == null && rends.Length > 0)
                    targetRenderer = rends[rends.Length - 1];
            }
            sphereCol = GetComponent<SphereCollider>();
            if (sphereCol != null) sphereCol.isTrigger = true;
            if (doseGradient == null || doseGradient.colorKeys.Length < 2)
            {
                doseGradient = new Gradient();
                doseGradient.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(0.2f, 0.9f, 0.3f), 0f),
                        new GradientColorKey(new Color(0.95f, 0.9f, 0.2f), 0.5f),
                        new GradientColorKey(new Color(0.95f, 0.2f, 0.15f), 1f),
                    },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            }
            base.Awake();
        }

        protected override void Start()
        {
            base.Start();
            UpdateIndicatorExistence();
            UpdateVisual(true);
        }

        protected override bool ShouldRegisterCollider(Collider c) => false;

        protected override void OnRegistered(RadiationManager m)
        {
            m.RegisterDosimeter(this);
            m.RegisterReadout(this);
        }

        protected override void OnUnregistered(RadiationManager m)
        {
            m.UnregisterDosimeter(this);
            m.UnregisterReadout(this);
        }

        protected override void OnDestroy()
        {
            if (indicator != null) Destroy(indicator.gameObject);
            base.OnDestroy();
        }

        void UpdateIndicatorExistence()
        {
            if (showIndicator && indicator == null && Application.isPlaying)
                indicator = DoseIndicator.Create(transform, name, 1.15f);
            else if (!showIndicator && indicator != null)
            {
                Destroy(indicator.gameObject);
                indicator = null;
            }
        }

        void Update()
        {
            if (decayPerSecond > 0f && dose > 0f)
                dose = Mathf.Max(0f, dose - decayPerSecond * Time.deltaTime);

            rateTimer += Time.deltaTime;
            if (rateTimer >= 0.25f)
            {
                DoseRate = windowAccum / rateTimer;
                windowAccum = 0f;
                rateTimer = 0f;
            }

            UpdateVisual(false);
            if (indicator != null && (Mathf.Abs(dose - lastIndDose) >= 0.05f || Mathf.Abs(DoseRate - lastIndRate) >= 0.05f))
            {
                lastIndDose = dose;
                lastIndRate = DoseRate;
                float t = CurrentGradientT();
                indicator.SetValue(t, doseGradient.Evaluate(t), $"{dose:F1} ({DoseRate:F1}/с)");
            }
        }

        float CurrentGradientT()
        {
            float x = logScale ? Mathf.Log(1f + dose) : dose;
            float max = logScale ? Mathf.Log(1f + doseForRed) : doseForRed;
            return Mathf.Clamp01(x / Mathf.Max(1e-4f, max));
        }

        public void RecordHit(float particleEnergy)
        {
            float d = dosePerHit * Mathf.Max(0.05f, particleEnergy);
            dose += d;
            windowAccum += d;
        }

        public override bool OnParticleHit(ParticleCore core, int index, RaycastHit hit)
        {
            RecordHit(core.GetEnergy(index));
            return false;
        }

        void UpdateVisual(bool force)
        {
            if (targetRenderer == null) return;
            float t = CurrentGradientT();
            if (!force && Mathf.Abs(t - shownT) < 0.002f) return;
            shownT = t;
            Color c = doseGradient.Evaluate(t);
            mpb.SetColor(BaseColorId, c * (1.0f + 0.4f * t));
            mpb.SetColor(ShadowColorId, c * (0.55f + 0.25f * t));
            mpb.SetColor(EmissionId, c * (0.12f + 0.9f * t));
            targetRenderer.SetPropertyBlock(mpb);
        }

        public override void CollectProperties(List<EditableProperty> props)
        {
            props.Add(EditableProperty.Slider("Чувствительность", 0.01f, 1f, () => dosePerHit, SetDosePerHit));
            props.Add(EditableProperty.Slider("Порог красного", 1f, 100f, () => doseForRed, SetThreshold));
            props.Add(EditableProperty.Toggle("Шкала над сферой", () => showIndicator ? 1f : 0f, v => ShowIndicator = v > 0.5f));
            props.Add(EditableProperty.Button("Сбросить дозу", ResetDose));
            base.CollectProperties(props);
        }
    }
}

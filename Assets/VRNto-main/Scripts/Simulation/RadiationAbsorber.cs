using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class RadiationAbsorber : RadiationObject
    {
        [SerializeField, Min(0f)] float linearAttenuationMu = 1.75f;
        [SerializeField, Min(0f)] float density = 1f;

        BoxCollider boxZone;
        float baseThickness = 1f;

        public BoxCollider BoxZone => boxZone;
        public override string DisplayName => $"Бетонная преграда ({name})";

        public float Density
        {
            get => density;
            set => density = float.IsFinite(value) ? Mathf.Clamp(value, 0f, 20f) : 1f;
        }

        public float LinearAttenuationMu
        {
            get => linearAttenuationMu;
            set => linearAttenuationMu = float.IsFinite(value) ? Mathf.Clamp(value, 0f, 50f) : 1f;
        }

        public float Thickness
        {
            get => baseThickness * transform.localScale.z;
            set
            {
                float v = float.IsFinite(value) ? Mathf.Clamp(value, 0.1f, 3f) : baseThickness;
                Vector3 s = transform.localScale;
                s.z = v / Mathf.Max(0.05f, baseThickness);
                transform.localScale = s;
            }
        }

        public float Transmission(float thickness) => Mathf.Exp(-linearAttenuationMu * density * thickness);

        protected override void Awake()
        {
            boxZone = GetComponent<BoxCollider>();
            if (boxZone != null)
            {
                boxZone.isTrigger = true;
                baseThickness = Mathf.Max(0.05f, boxZone.size.z);
            }
            base.Awake();
        }

        protected override bool ShouldRegisterCollider(Collider c) => !(c is BoxCollider) && !c.isTrigger;
        protected override void OnRegistered(RadiationManager m) => m.RegisterAbsorber(this);
        protected override void OnUnregistered(RadiationManager m) => m.UnregisterAbsorber(this);

        public override bool OnParticleHit(ParticleCore core, int index, RaycastHit hit)
        {
            Vector3 dir = core.GetVelocity(index).normalized;
            Collider col = hit.collider;
            float reach = col.bounds.size.magnitude + 0.1f;
            float thickness = 0f;
            Vector3 exitPoint = hit.point;
            if (col.Raycast(new Ray(hit.point + dir * reach, -dir), out RaycastHit back, reach))
            {
                exitPoint = back.point;
                thickness = Mathf.Max(0f, Vector3.Dot(exitPoint - hit.point, dir));
            }
            if (Random.value < Mathf.Exp(-linearAttenuationMu * density * thickness))
            {
                core.SetPosition(index, exitPoint + dir * 1e-3f);
                return false;
            }
            return true;
        }

        public override void CollectProperties(List<EditableProperty> props)
        {
            props.Add(EditableProperty.Slider("Плотность ρ", 0f, 10f, () => Density, v => Density = v));
            props.Add(EditableProperty.Slider("Коэфф. ослабления μ", 0f, 10f, () => LinearAttenuationMu, v => LinearAttenuationMu = v));
            if (boxZone != null)
                props.Add(EditableProperty.Slider("Толщина d (м)", 0.1f, 3f, () => Thickness, v => Thickness = v));
            props.Add(EditableProperty.Slider("Ширина/Высота", 0.3f, 3f,
                () => transform.localScale.x,
                v =>
                {
                    float c = Mathf.Clamp(v, 0.3f, 3f);
                    transform.localScale = new Vector3(c, c, transform.localScale.z);
                }));
            props.Add(EditableProperty.Slider("Поворот Y (°)", -180f, 180f,
                () => Mathf.DeltaAngle(0f, transform.eulerAngles.y),
                v => { var e = transform.eulerAngles; e.y = v; transform.eulerAngles = e; }));
        }
    }
}

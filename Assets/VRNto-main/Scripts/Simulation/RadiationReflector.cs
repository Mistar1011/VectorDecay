using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class RadiationReflector : RadiationObject
    {
        [SerializeField, Range(0f, 1f)] float reflectivity = 0.95f;

        public override string DisplayName => $"Зеркало ({name})";

        public float Reflectivity
        {
            get => reflectivity;
            set => reflectivity = float.IsFinite(value) ? Mathf.Clamp01(value) : 0.95f;
        }

        public override bool OnParticleHit(ParticleCore core, int index, RaycastHit hit)
        {
            if (Random.value > reflectivity) return true;

            Vector3 v = core.GetVelocity(index);
            Vector3 n = hit.normal;
            if (Vector3.Dot(v, n) > 0f) n = -n;

            Vector3 reflected = v - 2f * Vector3.Dot(v, n) * n;
            core.SetVelocity(index, reflected);
            core.SetPosition(index, hit.point + n * 0.01f);
            return false;
        }

        public override void CollectProperties(List<EditableProperty> props)
        {
            props.Add(EditableProperty.Slider("Отражение", 0f, 1f, () => Reflectivity, v => Reflectivity = v));
            base.CollectProperties(props);
        }
    }
}

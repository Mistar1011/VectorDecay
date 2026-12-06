using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class RadiationModerator : RadiationObject
    {
        [SerializeField, Min(0f)] float dragCoefficient = 2f;
        [SerializeField] BoxCollider zoneCollider;

        public override string DisplayName => $"Замедлитель ({name})";
        public BoxCollider ZoneCollider => zoneCollider;
        public float DragCoefficient => dragCoefficient;
        public void SetDrag(float value) => dragCoefficient = float.IsFinite(value) ? Mathf.Clamp(value, 0f, 20f) : 0f;

        protected override void Awake()
        {
            if (zoneCollider == null) zoneCollider = GetComponent<BoxCollider>();
            if (zoneCollider != null) zoneCollider.isTrigger = true;
            base.Awake();
        }

        protected override void Start()
        {
            base.Start();
            if (GetComponent<ZoneVisualizer>() == null) ZoneVisualizer.CreateFor(this);
        }

        protected override void OnRegistered(RadiationManager m) => m.RegisterModerator(this);
        protected override void OnUnregistered(RadiationManager m) => m.UnregisterModerator(this);

        public override bool OnParticleHit(ParticleCore core, int index, RaycastHit hit) => false;

        public override void CollectProperties(List<EditableProperty> props)
        {
            props.Add(EditableProperty.Slider("Торможение k (1/с)", 0f, 10f, () => DragCoefficient, SetDrag));
            base.CollectProperties(props);
        }
    }
}

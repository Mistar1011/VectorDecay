using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class AimHandle : RadiationObject, IIgnoreSelectionOutline
    {
        public override string DisplayName => "Прицел излучателя (перетаскивается ЛКМ)";

        protected override void Awake()
        {
            CanDelete = false;
            var sc = GetComponent<SphereCollider>();
            if (sc == null) sc = gameObject.AddComponent<SphereCollider>();
            sc.isTrigger = true;
            sc.radius = 0.35f;
            base.Awake();
        }

        protected override bool ShouldRegisterCollider(Collider c) => false;
        public override bool OnParticleHit(ParticleCore core, int index, RaycastHit hit) => false;

        public override void CollectProperties(List<EditableProperty> props)
        {
        }
    }
}

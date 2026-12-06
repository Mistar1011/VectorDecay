using UnityEngine;

namespace NTO.Radiation
{
    public class ReactorEmitterBridge : MonoBehaviour
    {
        [SerializeField] RadiationEmitter emitter;
        [SerializeField] ReactorPetals petals;

        public void Bind(RadiationEmitter e, ReactorPetals p)
        {
            emitter = e;
            petals = p;
        }

        void Update()
        {
            if (emitter == null || petals == null) return;

            petals.openAll = emitter.Emitting && emitter.Mode == EmissionMode.Isotropic;
            petals.maxOpenAngle = emitter.Emitting ? Mathf.Lerp(15f, 100f, emitter.NormalizedPower) : 0f;
            petals.targetPoint = emitter.AimTarget;
            petals.useCustomDirection = emitter.AimTarget == null;
            petals.customWorldDirection = emitter.BeamDirection;
            petals.directionThreshold = emitter.Mode == EmissionMode.Ray
                ? 0.85f
                : Mathf.Cos(Mathf.Clamp(emitter.ConeHalfAngleDeg * 1.35f, 8f, 80f) * Mathf.Deg2Rad);
        }
    }
}

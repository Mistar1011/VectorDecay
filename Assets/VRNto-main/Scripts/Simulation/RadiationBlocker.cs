using UnityEngine;

namespace NTO.Radiation
{
    public class RadiationBlocker : RadiationObject
    {
        public override string DisplayName => $"Глухой экран ({name})";
        public override bool OnParticleHit(ParticleCore core, int index, RaycastHit hit) => true;
    }
}

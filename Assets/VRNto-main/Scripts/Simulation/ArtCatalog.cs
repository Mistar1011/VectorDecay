using UnityEngine;

namespace NTO.Radiation
{
    public class ArtCatalog : ScriptableObject
    {
        [Header("Equipment Prefabs")]
        public GameObject corePrefab;
        public GameObject dosimeterPrefab;
        public GameObject magnetPrefab;
        public GameObject mirrorPrefab;
        public GameObject wallPillarPrefab;
        public GameObject secondaryCorePrefab;

        [Header("Environment Prefabs")]
        public GameObject roomBasePrefab;
        public GameObject hexPillarsPrefab;

        [Header("Materials")]
        public Material wallPillarMaterial;
        public Material absorberMaterial;
        public Material energyFieldMaterial;
        public Material glassShieldMaterial;
        public Material mirrorMaterial;
        public Material magnetMaterial;
        public Material dosimeterGlowMaterial;

        static ArtCatalog cached;

        public static ArtCatalog Load() =>
            cached != null ? cached : (cached = Resources.Load<ArtCatalog>("NTO/ArtCatalog"));
    }
}

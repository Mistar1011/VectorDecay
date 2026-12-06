using UnityEngine;

namespace NTO.Radiation
{
    public class ZoneVisualizer : MonoBehaviour, IIgnoreSelectionOutline
    {
        [SerializeField] Color magnetColor = new Color(0.25f, 0.75f, 1f, 0.14f);
        [SerializeField] Color moderatorColor = new Color(0.2f, 1f, 0.5f, 0.14f);
        [SerializeField, Min(0f)] float pulseSpeed = 2f;
        [SerializeField, Min(0f)] float pulseAmplitude = 0.35f;
        [SerializeField] int arrowsPerAxis = 3;
        [SerializeField, Min(0.01f)] float arrowScale = 0.35f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        Color baseVolumeColor;
        Material volumeMaterial;
        Material arrowMaterial;
        GameObject volumeGO;
        Transform arrowRoot;
        RadiationMagnet magnet;
        float pulseT;

        public static ZoneVisualizer CreateFor(RadiationMagnet m)
        {
            var vz = m.gameObject.AddComponent<ZoneVisualizer>();
            vz.magnet = m;
            vz.BuildFor(m.FieldCollider != null ? m.FieldCollider : m.GetComponent<Collider>(), true);
            return vz;
        }

        public static ZoneVisualizer CreateFor(RadiationModerator mod)
        {
            var vz = mod.gameObject.AddComponent<ZoneVisualizer>();
            vz.BuildFor(mod.ZoneCollider != null ? mod.ZoneCollider : mod.GetComponent<Collider>(), false);
            return vz;
        }

        void BuildFor(Collider bounds, bool isMagnet)
        {
            baseVolumeColor = isMagnet ? magnetColor : moderatorColor;
            volumeMaterial = MaterialLibrary.NewZone(baseVolumeColor);

            volumeGO = new GameObject("ZoneVolume");
            volumeGO.layer = 2;
            volumeGO.transform.SetParent(transform, false);
            volumeGO.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateBox(Vector3.one, "ZoneCube");
            var mr = volumeGO.AddComponent<MeshRenderer>();
            mr.sharedMaterial = volumeMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var box = bounds as BoxCollider;
            if (box != null)
            {
                volumeGO.transform.localPosition = box.center;
                volumeGO.transform.localScale = box.size;
            }
            else if (bounds != null)
            {
                var b = bounds.bounds;
                volumeGO.transform.position = b.center;
                volumeGO.transform.localScale = b.size;
                volumeGO.transform.rotation = Quaternion.identity;
            }

            arrowRoot = new GameObject("FieldArrows").transform;
            arrowRoot.SetParent(transform, false);

            if (isMagnet)
                BuildFieldArrows(box);
            else
                BuildModeratorGrid(box);
        }

        void BuildFieldArrows(BoxCollider box)
        {
            Vector3 center = box != null ? box.center : Vector3.zero;
            Vector3 size = box != null ? box.size : Vector3.one;

            Mesh arrowMesh = ProceduralMeshes.CreateArrow();
            arrowMaterial = MaterialLibrary.NewZone(new Color(0.85f, 0.95f, 1f, 0.75f));

            for (int x = 0; x < arrowsPerAxis; x++)
            for (int y = 0; y < arrowsPerAxis; y++)
            for (int z = 0; z < arrowsPerAxis; z++)
            {
                float fx = arrowsPerAxis == 1 ? 0.5f : x / (float)(arrowsPerAxis - 1);
                float fy = arrowsPerAxis == 1 ? 0.5f : y / (float)(arrowsPerAxis - 1);
                float fz = arrowsPerAxis == 1 ? 0.5f : z / (float)(arrowsPerAxis - 1);

                Vector3 local = center + new Vector3(
                    (fx - 0.5f) * size.x * 0.75f,
                    (fy - 0.5f) * size.y * 0.75f,
                    (fz - 0.5f) * size.z * 0.75f);

                var arrowGO = new GameObject($"BArrow_{x}{y}{z}");
                arrowGO.layer = 2;
                arrowGO.transform.SetParent(arrowRoot, false);
                arrowGO.transform.localPosition = local;
                arrowGO.transform.localScale = Vector3.one * arrowScale;

                arrowGO.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
                var mr = arrowGO.AddComponent<MeshRenderer>();
                mr.sharedMaterial = arrowMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            OrientArrowsToField();
        }

        public void OrientArrowsToField()
        {
            if (arrowRoot == null) return;
            if (magnet == null) magnet = GetComponent<RadiationMagnet>();
            bool active = magnet == null || (magnet.FieldEnabled && magnet.FieldStrength > 0.001f);
            if (arrowRoot.gameObject.activeSelf != active) arrowRoot.gameObject.SetActive(active);
            if (!active) return;

            Vector3 worldDir = magnet != null
                ? magnet.transform.TransformDirection(magnet.FieldDirection.normalized)
                : Vector3.up;
            if (worldDir.sqrMagnitude < 1e-6f) return;

            if (arrowMaterial != null && magnet != null)
            {
                Color arrowCol = magnet.FieldDirection.y >= 0f
                    ? new Color(1f, 0.42f, 0.3f, 0.82f)
                    : new Color(0.35f, 0.88f, 1f, 0.82f);
                arrowMaterial.SetColor(BaseColorId, arrowCol);
            }

            Quaternion worldRot = Quaternion.LookRotation(worldDir);
            for (int i = 0; i < arrowRoot.childCount; i++)
                arrowRoot.GetChild(i).rotation = worldRot;
        }

        void BuildModeratorGrid(BoxCollider box)
        {
            Vector3 center = box != null ? box.center : Vector3.zero;
            Vector3 size = box != null ? box.size : Vector3.one;

            int lines = arrowsPerAxis + 1;
            Mesh stripMesh = ProceduralMeshes.CreateQuad("Strip");

            for (int i = 0; i < lines; i++)
            {
                float t = i / (float)(lines - 1) - 0.5f;

                var h = new GameObject($"GridH_{i}");
                h.layer = 2;
                h.transform.SetParent(arrowRoot, false);
                h.transform.localPosition = center + new Vector3(0f, t * size.y * 0.9f, -size.z * 0.5f);
                h.transform.localScale = new Vector3(size.x * 0.9f, 0.025f, 1f);
                h.AddComponent<MeshFilter>().sharedMesh = stripMesh;
                var mrh = h.AddComponent<MeshRenderer>();
                mrh.sharedMaterial = volumeMaterial;
                mrh.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                var v = new GameObject($"GridV_{i}");
                v.layer = 2;
                v.transform.SetParent(arrowRoot, false);
                v.transform.localPosition = center + new Vector3(t * size.x * 0.9f, 0f, -size.z * 0.5f);
                v.transform.localScale = new Vector3(0.025f, size.y * 0.9f, 1f);
                v.AddComponent<MeshFilter>().sharedMesh = stripMesh;
                var mrv = v.AddComponent<MeshRenderer>();
                mrv.sharedMaterial = volumeMaterial;
                mrv.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        void Update()
        {
            pulseT += Time.deltaTime * pulseSpeed;
            if (volumeMaterial != null)
            {
                bool off = magnet != null && (!magnet.FieldEnabled || magnet.FieldStrength <= 0.001f);
                float alpha = off
                    ? 0.03f
                    : Mathf.Clamp01(baseVolumeColor.a * (1f + Mathf.Sin(pulseT * Mathf.PI * 2f) * pulseAmplitude));
                volumeMaterial.SetColor(BaseColorId, new Color(baseVolumeColor.r, baseVolumeColor.g, baseVolumeColor.b, alpha));
            }

            if (arrowRoot != null && magnet != null)
                OrientArrowsToField();
        }

        void OnDestroy()
        {
            if (volumeMaterial != null) { Destroy(volumeMaterial); volumeMaterial = null; }
            if (arrowMaterial != null) { Destroy(arrowMaterial); arrowMaterial = null; }
        }
    }
}

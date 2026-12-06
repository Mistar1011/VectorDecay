using UnityEngine;

namespace NTO.Radiation
{
    public class DoseIndicator : MonoBehaviour, IIgnoreSelectionOutline
    {
        [SerializeField] Transform target;
        [SerializeField, Min(0f)] float heightOffset = 0.9f;
        [SerializeField, Min(0.1f)] float barWidth = 1.2f;
        [SerializeField, Min(0.01f)] float barHeight = 0.12f;

        Transform barFill;
        MeshRenderer barFillRenderer;
        TextMesh label;
        Material bgMaterial;
        Material fillMaterial;
        Camera cachedCam;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public static DoseIndicator Create(Transform followTarget, string title, float barW = 1.2f)
        {
            var go = new GameObject($"DoseIndicator_{followTarget.name}");
            var di = go.AddComponent<DoseIndicator>();
            di.target = followTarget;
            di.barWidth = barW;
            di.heightOffset = ComputeHeightOffset(followTarget);
            di.Build(title);
            return di;
        }

        static float ComputeHeightOffset(Transform t)
        {
            if (t == null) return 0.9f;
            var col = t.GetComponentInChildren<Collider>();
            if (col != null)
                return Mathf.Max(0.7f, (col.bounds.max.y - t.position.y) + 0.45f);
            var ren = t.GetComponentInChildren<Renderer>();
            if (ren != null)
                return Mathf.Max(0.7f, (ren.bounds.max.y - t.position.y) + 0.45f);
            return 0.9f;
        }

        void Build(string title)
        {
            transform.SetParent(null);
            Mesh quad = ProceduralMeshes.CreateQuad("IndicatorQuad");

            var barRoot = new GameObject("Bar");
            barRoot.transform.SetParent(transform, false);

            var bg = new GameObject("Background");
            bg.layer = 2;
            bg.transform.SetParent(barRoot.transform, false);
            bg.transform.localScale = new Vector3(barWidth, barHeight, 1f);
            bg.AddComponent<MeshFilter>().sharedMesh = quad;
            var bgMr = bg.AddComponent<MeshRenderer>();
            bgMaterial = MaterialLibrary.NewZone(new Color(0f, 0f, 0f, 0.55f));
            bgMr.sharedMaterial = bgMaterial;
            bgMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var fill = new GameObject("Fill");
            fill.layer = 2;
            fill.transform.SetParent(barRoot.transform, false);
            fill.transform.localPosition = new Vector3(-barWidth * 0.5f, 0f, -0.01f);
            fill.transform.localScale = new Vector3(0.001f, barHeight * 0.8f, 1f);
            fill.AddComponent<MeshFilter>().sharedMesh = quad;
            barFillRenderer = fill.AddComponent<MeshRenderer>();
            fillMaterial = MaterialLibrary.NewZone(Color.green);
            barFillRenderer.sharedMaterial = fillMaterial;
            barFillRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            barFill = fill.transform;

            var labelGO = new GameObject("Label");
            labelGO.layer = 2;
            labelGO.transform.SetParent(transform, false);
            labelGO.transform.localPosition = new Vector3(0f, barHeight + 0.08f, 0f);
            label = labelGO.AddComponent<TextMesh>();
            label.text = title;
            label.fontSize = 48;
            label.characterSize = 0.08f;
            label.anchor = TextAnchor.LowerCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
        }

        public void AttachTo(Transform followTarget, float hOffset)
        {
            target = followTarget;
            heightOffset = hOffset;
        }

        void LateUpdate()
        {
            if (target == null)
            {
                Cleanup();
                Destroy(gameObject);
                return;
            }

            transform.position = target.position + Vector3.up * heightOffset;

            var cam = cachedCam != null ? cachedCam : (cachedCam = Camera.main);
            if (cam != null)
                transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
        }

        public bool HasTarget() => target != null;

        void Cleanup()
        {
            if (fillMaterial != null) { Destroy(fillMaterial); fillMaterial = null; }
            if (bgMaterial != null) { Destroy(bgMaterial); bgMaterial = null; }
        }

        void OnDestroy() => Cleanup();

        public void SetValue(float t01, Color color, string text)
        {
            float t = Mathf.Clamp01(t01);
            if (barFill != null)
            {
                float w = Mathf.Max(0.001f, barWidth * t);
                barFill.localScale = new Vector3(w, barHeight * 0.8f, 1f);
                barFill.localPosition = new Vector3(-barWidth * 0.5f + w * 0.5f, 0f, -0.01f);
            }
            if (fillMaterial != null)
                fillMaterial.SetColor(BaseColorId, color);
            if (label != null && text != null)
                label.text = text;
        }
    }
}

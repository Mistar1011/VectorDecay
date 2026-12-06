using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class RadiationMagnet : RadiationObject
    {
        [SerializeField, Min(0f)] float fieldStrength = 2f;
        [SerializeField] Vector3 fieldDirection = Vector3.up;
        [SerializeField] bool fieldEnabled = true;
        [SerializeField] BoxCollider fieldCollider;

        MeshRenderer topCapRenderer;
        MeshRenderer bottomCapRenderer;

        public override string DisplayName => $"Магнит ({name})";
        public BoxCollider FieldCollider => fieldCollider;

        public Vector3 CurrentField => fieldEnabled
            ? transform.TransformDirection(fieldDirection.normalized) * fieldStrength
            : Vector3.zero;

        public float FieldStrength
        {
            get => fieldStrength;
            set => fieldStrength = float.IsFinite(value) ? Mathf.Clamp(value, 0f, 10f) : 0f;
        }

        public Vector3 FieldDirection
        {
            get => fieldDirection;
            set
            {
                fieldDirection = value.sqrMagnitude < 1e-6f ? Vector3.up : value.normalized;
                UpdatePoleColors();
            }
        }

        public bool FieldEnabled
        {
            get => fieldEnabled;
            set { fieldEnabled = value; UpdatePoleColors(); }
        }

        protected override void Awake()
        {
            if (fieldCollider == null) fieldCollider = GetComponent<BoxCollider>();
            if (fieldCollider != null) fieldCollider.isTrigger = true;
            base.Awake();
        }

        protected override void Start()
        {
            base.Start();
            if (transform.childCount == 0)
            {
                EnsurePoleCaps();
                UpdatePoleColors();
            }
            if (GetComponent<ZoneVisualizer>() == null) ZoneVisualizer.CreateFor(this);
        }

        void EnsurePoleCaps()
        {
            if (topCapRenderer != null && bottomCapRenderer != null) return;
            Mesh capMesh = ProceduralMeshes.CreateBox(new Vector3(1.56f, 0.08f, 1.56f), "PoleCap");
            topCapRenderer = MakeCap("PoleCap_Top", new Vector3(0f, 2.02f, 0f), capMesh);
            bottomCapRenderer = MakeCap("PoleCap_Bottom", new Vector3(0f, 0.38f, 0f), capMesh);
        }

        MeshRenderer MakeCap(string capName, Vector3 localPos, Mesh mesh)
        {
            var existing = transform.Find(capName);
            if (existing != null) return existing.GetComponent<MeshRenderer>();
            var go = new GameObject(capName);
            go.layer = 2;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            return go.AddComponent<MeshRenderer>();
        }

        void UpdatePoleColors()
        {
            if (topCapRenderer == null || bottomCapRenderer == null) return;
            if (!fieldEnabled || fieldStrength <= 0.001f)
            {
                var offMat = MaterialLibrary.Lit("Steel", MaterialLibrary.Palette.Steel, 0.5f, 0.4f);
                topCapRenderer.sharedMaterial = offMat;
                bottomCapRenderer.sharedMaterial = offMat;
                return;
            }
            var nMat = MaterialLibrary.Lit("MagnetRed", MaterialLibrary.Palette.MagnetRed, 0.4f, 0.5f);
            var sMat = MaterialLibrary.Lit("MagnetBlue", MaterialLibrary.Palette.MagnetBlue, 0.4f, 0.5f);
            bool up = fieldDirection.y >= 0f;
            bottomCapRenderer.sharedMaterial = up ? nMat : sMat;
            topCapRenderer.sharedMaterial = up ? sMat : nMat;
        }

        protected override void OnRegistered(RadiationManager m) => m.RegisterMagnet(this);
        protected override void OnUnregistered(RadiationManager m) => m.UnregisterMagnet(this);

        public override bool OnParticleHit(ParticleCore core, int index, RaycastHit hit) => false;

        public override void CollectProperties(List<EditableProperty> props)
        {
            props.Add(EditableProperty.Toggle("Поле включено", () => fieldEnabled ? 1f : 0f, v => FieldEnabled = v > 0.5f));
            props.Add(EditableProperty.Slider("Сила магнита |B|", 0f, 10f, () => FieldStrength, v => FieldStrength = v));
            props.Add(EditableProperty.Choice("Направление B", new[] { "Вверх ↑", "Вниз ↓" },
                () => fieldDirection.y >= 0f ? 0f : 1f,
                v => FieldDirection = v < 0.5f ? Vector3.up : Vector3.down));
            base.CollectProperties(props);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, transform.TransformDirection(fieldDirection.normalized) * 2f);
        }
    }
}

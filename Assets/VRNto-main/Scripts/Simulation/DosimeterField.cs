using System.Collections.Generic;
using UnityEngine;

namespace NTO.Radiation
{
    public class DosimeterField : MonoBehaviour, IEditable
    {
        [SerializeField, Range(0, 200)] int count = 24;
        [SerializeField, Range(0.1f, 1.5f)] float sphereRadius = 0.25f;
        [SerializeField, Range(0.5f, 6f)] float spacing = 2.2f;
        [SerializeField, Range(0.2f, 4f)] float height = 1.2f;
        [SerializeField] Vector2 areaHalfExtents = new Vector2(12f, 12f);
        [SerializeField] bool showBars = false;
        [SerializeField] float doseForRed = 10f;

        readonly List<RadiationDosimeter> spheres = new List<RadiationDosimeter>();
        bool dirty = true;
        float rebuildDelay;

        public string DisplayName => "Поле дозиметров";
        public int Count { get => count; set { int v = Mathf.Clamp(value, 0, 200); if (v != count) { count = v; MarkDirty(); } } }
        public float SphereRadius { get => sphereRadius; set { float v = Mathf.Clamp(value, 0.1f, 1.5f); if (!Mathf.Approximately(v, sphereRadius)) { sphereRadius = v; MarkDirty(); } } }
        public float Spacing { get => spacing; set { float v = Mathf.Clamp(value, 0.5f, 6f); if (!Mathf.Approximately(v, spacing)) { spacing = v; MarkDirty(); } } }
        public float Height { get => height; set { float v = Mathf.Clamp(value, 0.2f, 4f); if (!Mathf.Approximately(v, height)) { height = v; MarkDirty(); } } }

        public IReadOnlyList<RadiationDosimeter> Spheres => spheres;

        void Awake()
        {
            if (transform.childCount > 0)
            {
                spheres.Clear();
                foreach (var d in GetComponentsInChildren<RadiationDosimeter>(true))
                    spheres.Add(d);
                dirty = false;
            }
        }

        void OnEnable() => SimulationEvents.DosimeterGrid = this;

        void OnDisable()
        {
            if (ReferenceEquals(SimulationEvents.DosimeterGrid, this))
                SimulationEvents.DosimeterGrid = null;
        }

        public void Configure(int newCount, float radius, float newSpacing, float newHeight, Vector2 halfExtents)
        {
            count = newCount; sphereRadius = radius; spacing = newSpacing; height = newHeight;
            areaHalfExtents = halfExtents;
            MarkDirty();
            rebuildDelay = 0f;
        }

        void MarkDirty() { dirty = true; rebuildDelay = 0.2f; }

        void Update()
        {
            if (!dirty) return;
            rebuildDelay -= Time.unscaledDeltaTime;
            if (rebuildDelay > 0f) return;
            dirty = false;
            Rebuild();
        }

        public void ResetDoses()
        {
            foreach (var s in spheres) if (s != null) s.ResetDose();
        }

        public void Rebuild()
        {
            foreach (var s in spheres)
            {
                if (s == null) continue;
                s.gameObject.SetActive(false);
                Destroy(s.gameObject);
            }
            spheres.Clear();
            if (count <= 0) return;

            Physics.SyncTransforms();

            int side = Mathf.CeilToInt(Mathf.Sqrt(count)) + 6;
            var cells = new List<Vector2Int>();
            for (int x = -side; x <= side; x++)
                for (int z = -side; z <= side; z++)
                    cells.Add(new Vector2Int(x, z));
            cells.Sort((a, b) => (a.x * a.x + a.y * a.y).CompareTo(b.x * b.x + b.y * b.y));

            int placed = 0;
            foreach (var c in cells)
            {
                if (placed >= count) break;
                Vector3 p = transform.position + new Vector3(c.x * spacing, 0f, c.y * spacing);
                p.y = height;
                if (Mathf.Abs(p.x - transform.position.x) > areaHalfExtents.x ||
                    Mathf.Abs(p.z - transform.position.z) > areaHalfExtents.y) continue;
                if (Physics.CheckSphere(p, Mathf.Min(sphereRadius * 1.3f, height * 0.95f), ~0, QueryTriggerInteraction.Ignore)) continue;

                var d = EquipmentFactory.CreateDosimeter(
                    $"GridDosimeter_{placed:00}", p, sphereRadius, doseForRed, showBars, false);
                d.transform.SetParent(transform, true);
                d.CanDelete = false;
                spheres.Add(d);
                placed++;
            }
        }

        public void CollectProperties(List<EditableProperty> props)
        {
            props.Add(EditableProperty.Slider("Количество сфер", 0f, 200f, () => count, v => Count = Mathf.RoundToInt(v)));
            props.Add(EditableProperty.Slider("Радиус сферы", 0.1f, 1.5f, () => sphereRadius, v => SphereRadius = v));
            props.Add(EditableProperty.Slider("Шаг сетки (м)", 0.5f, 6f, () => spacing, v => Spacing = v));
            props.Add(EditableProperty.Slider("Высота (м)", 0.2f, 4f, () => height, v => Height = v));
            props.Add(EditableProperty.Toggle("Шкалы над сферами", () => showBars ? 1f : 0f, v =>
            {
                showBars = v > 0.5f;
                foreach (var s in spheres) if (s != null) s.ShowIndicator = showBars;
            }));
            props.Add(EditableProperty.Button("Сбросить дозы сетки", ResetDoses));
        }
    }
}

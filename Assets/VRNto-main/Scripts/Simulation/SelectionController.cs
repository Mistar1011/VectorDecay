using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NTO.Radiation
{
    public class SelectionController : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] Material outlineMaterial;
        [SerializeField] LayerMask draggableMask = ~(1 << 2);

        RadiationObject selected;
        readonly List<Renderer> outlinedRenderers = new List<Renderer>();
        readonly List<Material[]> originalMats = new List<Material[]>();
        bool dragging;
        float dragPlaneY;
        Vector3 grabOffset;

        public RadiationObject Selected => selected;
        public event System.Action<RadiationObject> OnSelectionChanged;

        void Awake()
        {
            if (cam == null) cam = Camera.main;
            if (outlineMaterial == null) outlineMaterial = MaterialLibrary.Outline();
        }

        void Start() => Select(null);

        void Update()
        {
            if (cam == null) cam = Camera.main;

            if (selected != null && selected.gameObject == null)
            {
                selected = null;
                outlinedRenderers.Clear();
                originalMats.Clear();
                dragging = false;
                OnSelectionChanged?.Invoke(null);
                SimulationEvents.RaiseSelectionChanged(null);
            }

            bool overUI = (EventSystem.current && EventSystem.current.IsPointerOverGameObject())
                          || UILayoutRegistry.IsOverUI(Input.mousePosition);

            if (Input.GetMouseButtonDown(0))
            {
                if (!overUI)
                {
                    TrySelect();
                    if (selected != null) BeginDrag();
                }
            }
            else if (Input.GetMouseButton(0) && dragging && selected != null)
            {
                if (Input.mouseScrollDelta.y != 0f)
                    dragPlaneY = Mathf.Clamp(dragPlaneY + Input.mouseScrollDelta.y * 0.25f, 0f, 8f);
                DragSelected();
            }
            else if (Input.GetMouseButtonUp(0))
            {
                dragging = false;
            }

            if (selected != null)
            {
                float rot = 0f;
                if (Input.GetKey(KeyCode.Q)) rot -= 1f;
                if (Input.GetKey(KeyCode.E)) rot += 1f;
                if (rot != 0f)
                    selected.transform.Rotate(Vector3.up, rot * 90f * Time.unscaledDeltaTime, Space.World);

                if ((Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace)) && selected.CanDelete)
                {
                    var victim = selected;
                    Select(null);
                    victim.Delete();
                }
            }
        }

        void TrySelect()
        {
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f, draggableMask, QueryTriggerInteraction.Collide))
            {
                var obj = hit.collider.GetComponentInParent<RadiationObject>();
                if (obj != null && !obj.Selectable) obj = null;
                Select(obj);
            }
            else
            {
                Select(null);
            }
        }

        void BeginDrag()
        {
            if (cam == null || selected == null) return;
            dragPlaneY = selected.transform.position.y;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            Plane plane = new Plane(Vector3.up, new Vector3(0f, dragPlaneY, 0f));
            if (plane.Raycast(ray, out float enter))
            {
                grabOffset = selected.transform.position - ray.GetPoint(enter);
                dragging = true;
            }
        }

        void DragSelected()
        {
            if (cam == null || selected == null) return;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            Plane plane = new Plane(Vector3.up, new Vector3(0f, dragPlaneY, 0f));
            if (!plane.Raycast(ray, out float enter)) return;

            Vector3 p = ray.GetPoint(enter) + grabOffset;
            p.x = Mathf.Clamp(p.x, -14f, 14f);
            p.y = Mathf.Clamp(dragPlaneY, 0f, 8f);
            p.z = Mathf.Clamp(p.z, -14f, 14f);
            selected.transform.position = p;
        }

        public void Select(RadiationObject obj)
        {
            if (selected == obj) return;
            ClearOutline();

            selected = obj;
            dragging = false;

            if (selected != null) ApplyOutline();

            OnSelectionChanged?.Invoke(selected);
            SimulationEvents.RaiseSelectionChanged(selected);
        }

        void ApplyOutline()
        {
            if (outlineMaterial == null) outlineMaterial = MaterialLibrary.Outline();
            if (outlineMaterial == null) return;

            outlinedRenderers.Clear();
            originalMats.Clear();
            foreach (var r in selected.GetComponentsInChildren<Renderer>(false))
            {
                if (r.gameObject.layer == 2) continue;
                if (r.GetComponentInParent<IIgnoreSelectionOutline>() != null) continue;
                if (r.GetComponent<TextMesh>() != null) continue;
                var mats = r.sharedMaterials;
                outlinedRenderers.Add(r);
                originalMats.Add((Material[])mats.Clone());
                var withOutline = new Material[mats.Length + 1];
                mats.CopyTo(withOutline, 0);
                withOutline[mats.Length] = outlineMaterial;
                r.sharedMaterials = withOutline;
            }
        }

        void ClearOutline()
        {
            for (int i = 0; i < outlinedRenderers.Count; i++)
            {
                if (outlinedRenderers[i] != null && originalMats[i] != null)
                    outlinedRenderers[i].sharedMaterials = originalMats[i];
            }
            outlinedRenderers.Clear();
            originalMats.Clear();
        }
    }
}

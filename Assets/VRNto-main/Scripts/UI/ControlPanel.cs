using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NTO.Radiation
{
    public class ControlPanel : MonoBehaviour
    {
        sealed class DoseRowWidgets
        {
            public GameObject Root;
            public TMP_Text NameText;
            public TMP_Text MetaText;
            public RectTransform FillRect;
            public UnityEngine.UI.Image FillImage;
        }

        [Header("Inspector")]
        [SerializeField] GameObject inspectorCard;
        [SerializeField] TMP_Text selectedTitleText;
        [SerializeField] GameObject inspectorHint;
        [SerializeField] Transform inspectorPropsContainer;
        [SerializeField] UnityEngine.UI.Button deleteSelectedButton;

        [Header("Sandbox Spawner")]
        [SerializeField] GameObject sandboxCard;
        [SerializeField] Transform spawnGridContainer;
        [SerializeField] UnityEngine.UI.Button spawnButtonTemplate;

        [Header("Dosimeter Grid")]
        [SerializeField] GameObject gridCard;
        [SerializeField] Transform gridPropsContainer;

        [Header("Dose Monitor")]
        [SerializeField] GameObject doseMonitorCard;
        [SerializeField] Transform doseRowsContainer;
        [SerializeField] GameObject doseEmptyHint;
        [SerializeField] GameObject doseRowTemplate;

        [Header("Notifications")]
        [SerializeField] GameObject alertBanner;
        [SerializeField] TMP_Text alertText;

        [Header("Property Templates")]
        [SerializeField] UITemplateSet templates;

        UGUIPropertyBinder inspectorBinder;
        UGUIPropertyBinder gridBinder;
        ISandboxCatalog boundCatalog;
        readonly List<DoseRowWidgets> doseRows = new List<DoseRowWidgets>(16);

        IEditable selected;
        float doseRefreshTimer;
        float alertTimer;

        void Awake()
        {
            inspectorBinder = new UGUIPropertyBinder(inspectorPropsContainer, templates);
            gridBinder = new UGUIPropertyBinder(gridPropsContainer, templates);

            if (deleteSelectedButton != null)
            {
                deleteSelectedButton.onClick.AddListener(() =>
                {
                    if (selected is IDeletable del && del.CanDelete)
                    {
                        del.Delete();
                        selected = null;
                        SimulationEvents.RaiseSelectionChanged(null);
                        RefreshInspector();
                    }
                });
            }
        }

        void OnEnable()
        {
            selected = null;
            SimulationEvents.SelectionChanged += OnSelectionChanged;
            SimulationEvents.SceneBuilt += OnSceneBuilt;
            SimulationEvents.SecondaryActivated += OnSecondaryActivated;
            if (alertBanner != null) alertBanner.SetActive(false);
            SetCardsActive(true);
            RefreshInspector();
            RefreshSandboxCatalog();
        }

        void OnDisable()
        {
            SimulationEvents.SelectionChanged -= OnSelectionChanged;
            SimulationEvents.SceneBuilt -= OnSceneBuilt;
            SimulationEvents.SecondaryActivated -= OnSecondaryActivated;
            if (alertBanner != null) alertBanner.SetActive(false);
            SetCardsActive(false);
        }

        void OnSecondaryActivated(string sourceName)
        {
            if (alertBanner == null || alertText == null) return;
            alertText.text = $"Активирован вторичный источник: {sourceName}";
            alertBanner.SetActive(true);
            alertTimer = 4f;
        }

        void OnSelectionChanged(IEditable obj)
        {
            selected = obj;
            RefreshInspector();
        }

        void OnSceneBuilt(int _)
        {
            selected = null;
            boundCatalog = null;
            if (alertBanner != null) alertBanner.SetActive(false);
            RefreshInspector();
            RefreshSandboxCatalog();
        }

        void Update()
        {
            if (alertTimer > 0f)
            {
                alertTimer -= Time.unscaledDeltaTime;
                if (alertTimer <= 0f && alertBanner != null)
                    alertBanner.SetActive(false);
            }
            RefreshSandboxCatalog();
            RefreshInspector();

            var grid = SimulationEvents.DosimeterGrid;
            bool hasGrid = grid != null && !(grid is Object uo && uo == null);
            if (gridCard != null && gridCard.activeSelf != hasGrid)
                gridCard.SetActive(hasGrid);
            gridBinder?.BindOrSync(hasGrid ? grid : null);

            doseRefreshTimer += Time.unscaledDeltaTime;
            if (doseRefreshTimer >= 0.1f)
            {
                doseRefreshTimer = 0f;
                RefreshDoseMonitor();
            }
        }

        void RefreshSandboxCatalog()
        {
            if (spawnGridContainer == null || spawnButtonTemplate == null) return;
            var catalog = SimulationEvents.SandboxCatalog;
            if (ReferenceEquals(catalog, boundCatalog)) return;
            boundCatalog = catalog;

            for (int i = spawnGridContainer.childCount - 1; i >= 0; i--)
            {
                var c = spawnGridContainer.GetChild(i).gameObject;
                if (c != spawnButtonTemplate.gameObject) Destroy(c);
            }

            if (catalog == null || catalog.ItemNames.Count == 0)
            {
                if (sandboxCard != null) sandboxCard.SetActive(false);
                return;
            }

            if (sandboxCard != null) sandboxCard.SetActive(true);
            var items = catalog.ItemNames;
            for (int i = 0; i < items.Count; i++)
            {
                int idx = i;
                var btn = Instantiate(spawnButtonTemplate, spawnGridContainer, false);
                btn.gameObject.SetActive(true);
                var lbl = btn.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null) lbl.text = "+ " + items[i];
                btn.onClick.AddListener(() => catalog.SpawnItem(idx));
            }
        }

        void RefreshInspector()
        {
            if (inspectorCard == null) return;
            if (selected is Object uo && uo == null) selected = null;

            if (selected == null)
            {
                if (selectedTitleText != null) selectedTitleText.text = "Ничего не выбрано";
                if (inspectorHint != null && !inspectorHint.activeSelf) inspectorHint.SetActive(true);
                if (deleteSelectedButton != null && deleteSelectedButton.gameObject.activeSelf)
                    deleteSelectedButton.gameObject.SetActive(false);
                inspectorBinder?.Clear();
                return;
            }

            if (selectedTitleText != null) selectedTitleText.text = selected.DisplayName;
            if (inspectorHint != null && inspectorHint.activeSelf) inspectorHint.SetActive(false);
            inspectorBinder?.BindOrSync(selected);

            if (deleteSelectedButton != null)
            {
                bool canDel = selected is IDeletable del && del.CanDelete;
                if (deleteSelectedButton.gameObject.activeSelf != canDel)
                    deleteSelectedButton.gameObject.SetActive(canDel);
            }
        }

        void RefreshDoseMonitor()
        {
            if (doseRowsContainer == null || doseRowTemplate == null) return;
            var sim = SimulationLocator.Current;
            var readouts = sim != null ? sim.DoseReadouts : null;

            int activeCount = 0;
            if (readouts != null)
            {
                for (int i = 0; i < readouts.Count; i++)
                {
                    var r = readouts[i];
                    if (r == null || !r.ShowInMonitor) continue;

                    var row = GetOrCreateDoseRow(activeCount);
                    if (!row.Root.activeSelf) row.Root.SetActive(true);
                    if (row.NameText != null)
                    {
                        row.NameText.text = r.ReadoutName;
                        row.NameText.color = r.ReadoutColor;
                    }
                    if (row.MetaText != null)
                        row.MetaText.text = $"{r.Dose:F1}/{r.Threshold:F0} ({r.DoseRate:F1}/с) · {r.Status}";
                    float ratio = r.Threshold > 0.001f ? Mathf.Clamp01(r.Dose / r.Threshold) : 0f;
                    if (row.FillRect != null) row.FillRect.anchorMax = new Vector2(ratio, 1f);
                    if (row.FillImage != null) row.FillImage.color = r.ReadoutColor;
                    activeCount++;
                }
            }

            for (int i = activeCount; i < doseRows.Count; i++)
                if (doseRows[i].Root.activeSelf) doseRows[i].Root.SetActive(false);

            if (doseEmptyHint != null && doseEmptyHint.activeSelf != (activeCount == 0))
                doseEmptyHint.SetActive(activeCount == 0);
        }

        DoseRowWidgets GetOrCreateDoseRow(int index)
        {
            if (index < doseRows.Count) return doseRows[index];

            var go = Instantiate(doseRowTemplate, doseRowsContainer, false);
            go.SetActive(true);
            var top = go.transform.Find("Top");
            var nameTf = top != null ? top.Find("Name") : null;
            var metaTf = top != null ? top.Find("Meta") : null;
            var barBg = go.transform.Find("BarBg");
            var fillTf = barBg != null ? barBg.Find("Fill") : null;

            var widgets = new DoseRowWidgets
            {
                Root = go,
                NameText = nameTf != null ? nameTf.GetComponent<TMP_Text>() : null,
                MetaText = metaTf != null ? metaTf.GetComponent<TMP_Text>() : null,
                FillRect = fillTf != null ? fillTf.GetComponent<RectTransform>() : null,
                FillImage = fillTf != null ? fillTf.GetComponent<UnityEngine.UI.Image>() : null
            };
            doseRows.Add(widgets);
            return widgets;
        }

        void SetCardsActive(bool active)
        {
            if (inspectorCard != null) inspectorCard.SetActive(active);
            if (sandboxCard != null) sandboxCard.SetActive(active);
            if (gridCard != null) gridCard.SetActive(active);
            if (doseMonitorCard != null) doseMonitorCard.SetActive(active);
        }
    }
}

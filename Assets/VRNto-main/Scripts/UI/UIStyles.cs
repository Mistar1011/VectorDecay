using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NTO.Radiation
{
    public static class UIPalette
    {
        public static readonly Color PanelBg = new Color(0.110f, 0.125f, 0.145f, 0.90f);
        public static readonly Color CardBg = new Color(0.145f, 0.165f, 0.192f, 0.96f);
        public static readonly Color ButtonBg = new Color(0.200f, 0.225f, 0.260f, 1.00f);
        public static readonly Color Border = new Color(0.260f, 0.295f, 0.345f, 1.00f);
        public static readonly Color Accent = new Color(0.231f, 0.510f, 0.965f, 1.00f);
        public static readonly Color AccentMuted = new Color(0.231f, 0.510f, 0.965f, 0.28f);
        public static readonly Color Warn = new Color(0.851f, 0.467f, 0.024f, 1.00f);
        public static readonly Color Danger = new Color(0.820f, 0.200f, 0.200f, 1.00f);
        public static readonly Color TextPrimary = new Color(0.920f, 0.935f, 0.955f, 1.00f);
        public static readonly Color TextSecondary = new Color(0.620f, 0.660f, 0.720f, 1.00f);
    }

    public class RadiationHud : MonoBehaviour
    {
        [SerializeField] GameObject leftPanel;
        [SerializeField] GameObject rightPanel;
        [SerializeField] UnityEngine.UI.Button togglePanelsButton;
        [SerializeField] TMP_Text togglePanelsLabel;

        bool sidePanelsVisible = true;

        void Awake()
        {
            if (togglePanelsButton != null)
                togglePanelsButton.onClick.AddListener(ToggleSidePanels);
            ApplySidePanels();
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
                ToggleSidePanels();
        }

        public void ToggleSidePanels()
        {
            sidePanelsVisible = !sidePanelsVisible;
            ApplySidePanels();
        }

        void ApplySidePanels()
        {
            if (leftPanel != null) leftPanel.SetActive(sidePanelsVisible);
            if (rightPanel != null) rightPanel.SetActive(sidePanelsVisible);
            if (togglePanelsLabel != null)
                togglePanelsLabel.text = sidePanelsVisible ? "Скрыть [Tab]" : "Панели [Tab]";
        }
    }

    [Serializable]
    public sealed class UITemplateSet
    {
        public GameObject sliderRowTemplate;
        public GameObject toggleRowTemplate;
        public GameObject choiceRowTemplate;
        public UnityEngine.UI.Button choiceSegmentTemplate;
        public UnityEngine.UI.Button buttonRowTemplate;
    }

    public sealed class UGUIPropertyBinder
    {
        struct SchemaItem
        {
            public EditableKind Kind;
            public string Label;
            public int OptionCount;
        }

        readonly Transform container;
        readonly UITemplateSet templates;
        readonly List<EditableProperty> propBuffer = new List<EditableProperty>(16);
        readonly List<SchemaItem> schema = new List<SchemaItem>(16);
        readonly List<Action> syncActions = new List<Action>(16);
        IEditable currentTarget;

        public UGUIPropertyBinder(Transform container, UITemplateSet templates)
        {
            this.container = container;
            this.templates = templates;
        }

        public void Clear()
        {
            currentTarget = null;
            schema.Clear();
            syncActions.Clear();
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(container.GetChild(i).gameObject);
        }

        public void BindOrSync(IEditable target)
        {
            if (container == null || templates == null) return;
            if (target is UnityEngine.Object uo && uo == null) target = null;
            if (target == null)
            {
                if (currentTarget != null || container.childCount > 0) Clear();
                return;
            }

            propBuffer.Clear();
            target.CollectProperties(propBuffer);

            if (!ReferenceEquals(target, currentTarget) || SchemaChanged(propBuffer))
                Rebuild(target, propBuffer);
            else
                SyncValues();
        }

        bool SchemaChanged(List<EditableProperty> props)
        {
            if (props.Count != schema.Count) return true;
            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                int optCount = p.Options != null ? p.Options.Length : 0;
                if (schema[i].Kind != p.Kind || schema[i].Label != p.Label || schema[i].OptionCount != optCount)
                    return true;
            }
            return false;
        }

        void Rebuild(IEditable target, List<EditableProperty> props)
        {
            Clear();
            currentTarget = target;

            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                schema.Add(new SchemaItem
                {
                    Kind = p.Kind,
                    Label = p.Label,
                    OptionCount = p.Options != null ? p.Options.Length : 0
                });

                switch (p.Kind)
                {
                    case EditableKind.Slider: BuildSlider(p); break;
                    case EditableKind.Toggle: BuildToggle(p); break;
                    case EditableKind.Choice: BuildChoice(p); break;
                    case EditableKind.Button: BuildButton(p); break;
                }
            }
        }

        void SyncValues()
        {
            for (int i = 0; i < syncActions.Count; i++)
                syncActions[i]?.Invoke();
        }

        void BuildSlider(EditableProperty p)
        {
            if (templates.sliderRowTemplate == null) return;
            var go = UnityEngine.Object.Instantiate(templates.sliderRowTemplate, container, false);
            go.SetActive(true);

            var label = FindText(go.transform, "Label");
            var valText = FindText(go.transform, "Value");
            var slider = go.GetComponentInChildren<UnityEngine.UI.Slider>(true);

            if (label != null) label.text = p.Label;
            if (slider != null)
            {
                slider.minValue = p.Min;
                slider.maxValue = p.Max;
                slider.SetValueWithoutNotify(p.Get());
                slider.onValueChanged.AddListener(nv =>
                {
                    p.Set(nv);
                    if (valText != null) valText.text = FormatValue(nv, p.Max);
                });
            }
            if (valText != null) valText.text = FormatValue(p.Get(), p.Max);

            syncActions.Add(() =>
            {
                float cur = p.Get();
                if (valText != null) valText.text = FormatValue(cur, p.Max);
                if (slider != null && !Mathf.Approximately(slider.value, cur))
                    slider.SetValueWithoutNotify(cur);
            });
        }

        void BuildToggle(EditableProperty p)
        {
            if (templates.toggleRowTemplate == null) return;
            var go = UnityEngine.Object.Instantiate(templates.toggleRowTemplate, container, false);
            go.SetActive(true);

            var label = FindText(go.transform, "Label");
            var btn = go.GetComponentInChildren<UnityEngine.UI.Button>(true);
            var btnText = btn != null ? btn.GetComponentInChildren<TMP_Text>(true) : null;
            var btnBg = btn != null ? btn.GetComponent<UnityEngine.UI.Image>() : null;

            if (label != null) label.text = p.Label;

            void ApplyVisual(bool on)
            {
                if (btnText != null) btnText.text = on ? "ВКЛ" : "ВЫКЛ";
                if (btnBg != null) btnBg.color = on ? UIPalette.Accent : UIPalette.ButtonBg;
            }

            ApplyVisual(p.Get() > 0.5f);
            if (btn != null)
            {
                btn.onClick.AddListener(() =>
                {
                    bool next = !(p.Get() > 0.5f);
                    p.Set(next ? 1f : 0f);
                    ApplyVisual(next);
                });
            }

            syncActions.Add(() => ApplyVisual(p.Get() > 0.5f));
        }

        void BuildChoice(EditableProperty p)
        {
            if (templates.choiceRowTemplate == null || templates.choiceSegmentTemplate == null) return;
            var go = UnityEngine.Object.Instantiate(templates.choiceRowTemplate, container, false);
            go.SetActive(true);

            var label = FindText(go.transform, "Label");
            if (label != null) label.text = p.Label;

            var group = go.transform.Find("Group");
            if (group == null) return;

            int count = p.Options != null ? p.Options.Length : 0;
            var images = new UnityEngine.UI.Image[count];

            void ApplyActive(int sel)
            {
                for (int j = 0; j < images.Length; j++)
                {
                    if (images[j] != null)
                        images[j].color = j == sel ? UIPalette.Accent : UIPalette.ButtonBg;
                }
            }

            for (int idx = 0; idx < count; idx++)
            {
                int captured = idx;
                var seg = UnityEngine.Object.Instantiate(templates.choiceSegmentTemplate, group, false);
                seg.gameObject.SetActive(true);
                var t = seg.GetComponentInChildren<TMP_Text>(true);
                if (t != null) t.text = p.Options[idx];
                images[idx] = seg.GetComponent<UnityEngine.UI.Image>();
                seg.onClick.AddListener(() =>
                {
                    p.Set(captured);
                    ApplyActive(captured);
                });
            }

            ApplyActive(count > 0 ? Mathf.Clamp(Mathf.RoundToInt(p.Get()), 0, count - 1) : 0);

            syncActions.Add(() =>
            {
                if (count <= 0) return;
                ApplyActive(Mathf.Clamp(Mathf.RoundToInt(p.Get()), 0, count - 1));
            });
        }

        void BuildButton(EditableProperty p)
        {
            if (templates.buttonRowTemplate == null) return;
            var btn = UnityEngine.Object.Instantiate(templates.buttonRowTemplate, container, false);
            btn.gameObject.SetActive(true);
            var t = btn.GetComponentInChildren<TMP_Text>(true);
            if (t != null) t.text = p.Label;
            btn.onClick.AddListener(() => p.Invoke?.Invoke());
        }

        static TMP_Text FindText(Transform root, string childName)
        {
            var tf = root.Find(childName);
            return tf != null ? tf.GetComponent<TMP_Text>() : null;
        }

        static string FormatValue(float v, float max) => max >= 100f ? $"{v:F0}" : $"{v:F2}";
    }
}

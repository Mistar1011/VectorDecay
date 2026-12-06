using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace NTO.Radiation.Editor
{
    public static class CanvasPrefabBuilder
    {
        const string UiDir = "Assets/VRNto-main/UI";
        const string FontDir = "Assets/VRNto-main/UI/Fonts";
        public const string PrefabPath = "Assets/VRNto-main/UI/SimulationCanvas.prefab";

        static TMP_FontAsset cachedFont;

        public static GameObject EnsureCanvasPrefab()
        {
            Directory.CreateDirectory(UiDir);
            Directory.CreateDirectory(FontDir);

            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            cachedFont = EnsureCyrillicFont();

            var root = new GameObject("SimulationCanvas");
            try
            {
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;

                var scaler = root.AddComponent<UnityEngine.UI.CanvasScaler>();
                scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                root.AddComponent<UnityEngine.UI.GraphicRaycaster>();

                var topBar = CreatePanel("TopBar", root.transform, UIPalette.PanelBg, raycast: true);
                var topRt = topBar.GetComponent<RectTransform>();
                topRt.anchorMin = new Vector2(0f, 1f);
                topRt.anchorMax = new Vector2(1f, 1f);
                topRt.pivot = new Vector2(0.5f, 1f);
                topRt.offsetMin = new Vector2(12f, -60f);
                topRt.offsetMax = new Vector2(-12f, -10f);

                var topHlg = topBar.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                topHlg.padding = new RectOffset(12, 12, 7, 7);
                topHlg.spacing = 8f;
                topHlg.childAlignment = TextAnchor.MiddleLeft;
                topHlg.childControlWidth = true;
                topHlg.childControlHeight = true;
                topHlg.childForceExpandWidth = false;
                topHlg.childForceExpandHeight = true;

                var titleTxt = CreateText("TitleText", topBar.transform, "Радиационный стенд", 15, FontStyles.Bold, UIPalette.TextPrimary);
                titleTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 175f;

                var sceneTabs = CreateRect("SceneTabs", topBar.transform);
                var tabsHlg = sceneTabs.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                tabsHlg.spacing = 6f;
                tabsHlg.childAlignment = TextAnchor.MiddleLeft;
                tabsHlg.childControlWidth = true;
                tabsHlg.childControlHeight = true;
                tabsHlg.childForceExpandWidth = false;
                tabsHlg.childForceExpandHeight = true;
                var sceneTabTemplate = CreateButton("SceneTabTemplate", sceneTabs.transform, "1. Сцена", UIPalette.ButtonBg, 13, 155f, 32f);
                sceneTabTemplate.gameObject.SetActive(false);

                var spacer = CreateRect("Spacer", topBar.transform);
                spacer.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

                var pauseBtn = CreateButton("PauseButton", topBar.transform, "Пауза [P]", UIPalette.Accent, 13, 120f, 32f);
                var speedDownBtn = CreateButton("SpeedDownButton", topBar.transform, "-", UIPalette.ButtonBg, 14, 30f, 32f);
                var speedLabel = CreateText("SpeedLabel", topBar.transform, "1.00×", 13, FontStyles.Bold, UIPalette.TextPrimary, TextAlignmentOptions.Center);
                speedLabel.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 52f;
                var speedSlider = CreateSlider("SpeedSlider", topBar.transform, 96f, 24f, 0.1f, 4f, 1f);
                var speedUpBtn = CreateButton("SpeedUpButton", topBar.transform, "+", UIPalette.ButtonBg, 14, 30f, 32f);
                var resetPartBtn = CreateButton("ResetParticlesButton", topBar.transform, "Сброс частиц [R]", UIPalette.ButtonBg, 13, 136f, 32f);
                var resetSceneBtn = CreateButton("ResetSceneButton", topBar.transform, "Сброс сцены [H]", UIPalette.ButtonBg, 13, 132f, 32f);
                var toggleLegendBtn = CreateButton("ToggleLegendButton", topBar.transform, "? [L]", UIPalette.ButtonBg, 13, 52f, 32f);
                var togglePanelsBtn = CreateButton("TogglePanelsButton", topBar.transform, "Скрыть [Tab]", UIPalette.ButtonBg, 13, 108f, 32f);

                var leftPanel = CreateRect("LeftPanel", root.transform);
                var leftRt = leftPanel.GetComponent<RectTransform>();
                leftRt.anchorMin = new Vector2(0f, 0f);
                leftRt.anchorMax = new Vector2(0f, 1f);
                leftRt.pivot = new Vector2(0f, 0.5f);
                leftRt.offsetMin = new Vector2(12f, 12f);
                leftRt.offsetMax = new Vector2(348f, -68f);

                var leftVlg = leftPanel.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
                leftVlg.spacing = 8f;
                leftVlg.childControlWidth = true;
                leftVlg.childControlHeight = true;
                leftVlg.childForceExpandWidth = true;
                leftVlg.childForceExpandHeight = false;

                var telemetryCard = CreateCard("TelemetryCard", leftPanel.transform, out var telemetryContent);
                telemetryCard.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
                CreateHeader("Header", telemetryContent, "Телеметрия");

                var row1 = CreateStatRow(telemetryContent, "FPS:", "60", out var fpsText, "CPU / GPU:", "0.0 / 0.0 мс", out var cpuGpuText);
                var row2 = CreateStatRow(telemetryContent, "Шаг ядра:", "0.00 мс", out var coreStepText, "Объекты:", "0", out var objectsText);
                var row3 = CreateStatRow(telemetryContent, "Частицы:", "0 / 30000", out var particlesText, null, null, out _);
                var particleBarFill = CreateProgressBar("ParticleBar", telemetryContent, 7f, UIPalette.Accent);
                var totalsText = CreateText("TotalsText", telemetryContent, "Испущено: 0  |  Погл.: 0  |  Расп.: 0", 12, FontStyles.Normal, UIPalette.TextSecondary);

                var doseCard = CreateCard("DoseMonitorCard", leftPanel.transform, out var doseContent);
                var doseCardLe = doseCard.AddComponent<UnityEngine.UI.LayoutElement>();
                doseCardLe.flexibleHeight = 1f;
                doseCardLe.minHeight = 140f;
                CreateHeader("Header", doseContent, "Монитор доз");
                var doseEmptyHint = CreateText("DoseEmptyHint", doseContent, "Нет активных датчиков на сцене.", 12, FontStyles.Normal, UIPalette.TextSecondary);
                var doseScrollContent = CreateScrollView("DoseScrollView", doseContent, out _);
                doseScrollContent.transform.parent.parent.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1f;

                var legendCard = CreateCard("LegendCard", leftPanel.transform, out var legendContent);
                legendCard.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
                CreateHeader("Header", legendContent, "Управление [L]");
                CreateText("L1", legendContent, "ЛКМ — выделить и перемещать объект", 12, FontStyles.Normal, UIPalette.TextPrimary);
                CreateText("L2", legendContent, "Колесо — высота  |  Q / E — поворот", 12, FontStyles.Normal, UIPalette.TextPrimary);
                CreateText("L3", legendContent, "Del — удалить  |  Tab — скрыть панели", 12, FontStyles.Normal, UIPalette.TextPrimary);
                CreateText("L4", legendContent, "P / R / H — пауза / частицы / сцена", 12, FontStyles.Normal, UIPalette.TextPrimary);
                CreateText("L5", legendContent, "[ ] / 1–4 — скорость / переключение сцен", 12, FontStyles.Normal, UIPalette.TextPrimary);
                CreateLegendSwatches(legendContent);

                var rightPanel = CreatePanel("RightPanel", root.transform, UIPalette.PanelBg, raycast: true);
                var rightRt = rightPanel.GetComponent<RectTransform>();
                rightRt.anchorMin = new Vector2(1f, 0f);
                rightRt.anchorMax = new Vector2(1f, 1f);
                rightRt.pivot = new Vector2(1f, 0.5f);
                rightRt.offsetMin = new Vector2(-360f, 12f);
                rightRt.offsetMax = new Vector2(-12f, -68f);

                var rightScrollContent = CreateScrollView("RightScrollView", rightPanel.transform, out var rightScrollRt);
                StretchFill(rightScrollRt, 6f);
                var rightContentVlg = rightScrollContent.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
                rightContentVlg.spacing = 8f;
                rightContentVlg.padding = new RectOffset(4, 10, 4, 4);

                var inspectorCard = CreateCard("InspectorCard", rightScrollContent.transform, out var inspectorContent);
                CreateHeader("Header", inspectorContent, "Выделенный объект");
                var selectedTitle = CreateText("SelectedTitle", inspectorContent, "Ничего не выбрано", 13, FontStyles.Bold, UIPalette.TextPrimary);
                var inspectorHint = CreateText("InspectorHint", inspectorContent, "Кликните ЛКМ по объекту на сцене для перемещения и настройки.", 12, FontStyles.Normal, UIPalette.TextSecondary);
                var inspectorProps = CreateVerticalContainer("InspectorProps", inspectorContent, 6f);
                var deleteSelectedBtn = CreateButton("DeleteSelectedButton", inspectorContent, "Удалить объект [Del]", UIPalette.Danger, 13, 0f, 30f);

                var sandboxCard = CreateCard("SandboxCard", rightScrollContent.transform, out var sandboxContent);
                CreateHeader("Header", sandboxContent, "Добавить на сцену");
                var spawnGrid = CreateRect("SpawnGrid", sandboxContent);
                var gridLayout = spawnGrid.AddComponent<UnityEngine.UI.GridLayoutGroup>();
                gridLayout.cellSize = new Vector2(146f, 32f);
                gridLayout.spacing = new Vector2(6f, 6f);
                gridLayout.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
                gridLayout.constraintCount = 2;
                var spawnBtnTemplate = CreateButton("SpawnButtonTemplate", spawnGrid.transform, "+ Объект", UIPalette.ButtonBg, 12, 146f, 32f);
                spawnBtnTemplate.gameObject.SetActive(false);

                var emitterCard = CreateCard("EmitterCard", rightScrollContent.transform, out var emitterContent);
                CreateHeader("Header", emitterContent, "Излучатель");
                var emitterProps = CreateVerticalContainer("EmitterProps", emitterContent, 6f);

                var gridCard = CreateCard("GridCard", rightScrollContent.transform, out var gridContent);
                CreateHeader("Header", gridContent, "Поле сфер-дозиметров");
                var gridProps = CreateVerticalContainer("GridProps", gridContent, 6f);

                var templatesRoot = CreateRect("Templates", root.transform);
                templatesRoot.SetActive(false);

                var alertBanner = CreatePanel("AlertBanner", root.transform, new Color(0.18f, 0.14f, 0.08f, 0.94f), raycast: false);
                var alertRt = alertBanner.GetComponent<RectTransform>();
                alertRt.anchorMin = new Vector2(0.5f, 1f);
                alertRt.anchorMax = new Vector2(0.5f, 1f);
                alertRt.pivot = new Vector2(0.5f, 1f);
                alertRt.anchoredPosition = new Vector2(0f, -68f);
                alertRt.sizeDelta = new Vector2(440f, 34f);
                var alertText = CreateText("AlertText", alertBanner.transform, "Активирован вторичный источник", 13, FontStyles.Bold, new Color(0.98f, 0.80f, 0.35f, 1f), TextAlignmentOptions.Center);
                StretchFill(alertText.rectTransform, 6f);
                alertBanner.SetActive(false);

                var sliderRowTpl = CreateSliderRowTemplate(templatesRoot.transform);
                var toggleRowTpl = CreateToggleRowTemplate(templatesRoot.transform);
                var choiceRowTpl = CreateChoiceRowTemplate(templatesRoot.transform, out var choiceSegTpl);
                var buttonRowTpl = CreateButton("ButtonRowTemplate", templatesRoot.transform, "Действие", UIPalette.ButtonBg, 13, 0f, 28f);
                var doseRowTpl = CreateDoseRowTemplate(templatesRoot.transform);

                var hud = root.AddComponent<RadiationHud>();
                var soHud = new SerializedObject(hud);
                soHud.FindProperty("leftPanel").objectReferenceValue = leftPanel;
                soHud.FindProperty("rightPanel").objectReferenceValue = rightPanel;
                soHud.FindProperty("togglePanelsButton").objectReferenceValue = togglePanelsBtn;
                soHud.FindProperty("togglePanelsLabel").objectReferenceValue = togglePanelsBtn.GetComponentInChildren<TMP_Text>(true);
                soHud.ApplyModifiedPropertiesWithoutUndo();

                var dbg = root.AddComponent<DebugPanel>();
                var soDbg = new SerializedObject(dbg);
                soDbg.FindProperty("topBar").objectReferenceValue = topBar;
                soDbg.FindProperty("telemetryCard").objectReferenceValue = telemetryCard;
                soDbg.FindProperty("sceneTabsContainer").objectReferenceValue = sceneTabs.transform;
                soDbg.FindProperty("sceneTabTemplate").objectReferenceValue = sceneTabTemplate;
                soDbg.FindProperty("pauseButton").objectReferenceValue = pauseBtn;
                soDbg.FindProperty("pauseLabel").objectReferenceValue = pauseBtn.GetComponentInChildren<TMP_Text>(true);
                soDbg.FindProperty("pauseImage").objectReferenceValue = pauseBtn.GetComponent<UnityEngine.UI.Image>();
                soDbg.FindProperty("speedDownButton").objectReferenceValue = speedDownBtn;
                soDbg.FindProperty("speedUpButton").objectReferenceValue = speedUpBtn;
                soDbg.FindProperty("speedSlider").objectReferenceValue = speedSlider;
                soDbg.FindProperty("speedLabel").objectReferenceValue = speedLabel;
                soDbg.FindProperty("resetParticlesButton").objectReferenceValue = resetPartBtn;
                soDbg.FindProperty("resetSceneButton").objectReferenceValue = resetSceneBtn;
                soDbg.FindProperty("fpsText").objectReferenceValue = fpsText;
                soDbg.FindProperty("cpuGpuText").objectReferenceValue = cpuGpuText;
                soDbg.FindProperty("coreStepText").objectReferenceValue = coreStepText;
                soDbg.FindProperty("objectsText").objectReferenceValue = objectsText;
                soDbg.FindProperty("particlesText").objectReferenceValue = particlesText;
                soDbg.FindProperty("totalsText").objectReferenceValue = totalsText;
                soDbg.FindProperty("particleBarFill").objectReferenceValue = particleBarFill;
                soDbg.ApplyModifiedPropertiesWithoutUndo();

                var em = root.AddComponent<EmitterPanel>();
                var soEm = new SerializedObject(em);
                soEm.FindProperty("emitterCard").objectReferenceValue = emitterCard;
                soEm.FindProperty("propsContainer").objectReferenceValue = emitterProps.transform;
                WireTemplates(soEm.FindProperty("templates"), sliderRowTpl, toggleRowTpl, choiceRowTpl, choiceSegTpl, buttonRowTpl);
                soEm.ApplyModifiedPropertiesWithoutUndo();

                var ctrl = root.AddComponent<ControlPanel>();
                var soCtrl = new SerializedObject(ctrl);
                soCtrl.FindProperty("inspectorCard").objectReferenceValue = inspectorCard;
                soCtrl.FindProperty("selectedTitleText").objectReferenceValue = selectedTitle;
                soCtrl.FindProperty("inspectorHint").objectReferenceValue = inspectorHint.gameObject;
                soCtrl.FindProperty("inspectorPropsContainer").objectReferenceValue = inspectorProps.transform;
                soCtrl.FindProperty("deleteSelectedButton").objectReferenceValue = deleteSelectedBtn;
                soCtrl.FindProperty("sandboxCard").objectReferenceValue = sandboxCard;
                soCtrl.FindProperty("spawnGridContainer").objectReferenceValue = spawnGrid.transform;
                soCtrl.FindProperty("spawnButtonTemplate").objectReferenceValue = spawnBtnTemplate;
                soCtrl.FindProperty("gridCard").objectReferenceValue = gridCard;
                soCtrl.FindProperty("gridPropsContainer").objectReferenceValue = gridProps.transform;
                soCtrl.FindProperty("doseMonitorCard").objectReferenceValue = doseCard;
                soCtrl.FindProperty("doseRowsContainer").objectReferenceValue = doseScrollContent.transform;
                soCtrl.FindProperty("doseEmptyHint").objectReferenceValue = doseEmptyHint.gameObject;
                soCtrl.FindProperty("doseRowTemplate").objectReferenceValue = doseRowTpl;
                soCtrl.FindProperty("alertBanner").objectReferenceValue = alertBanner;
                soCtrl.FindProperty("alertText").objectReferenceValue = alertText;
                WireTemplates(soCtrl.FindProperty("templates"), sliderRowTpl, toggleRowTpl, choiceRowTpl, choiceSegTpl, buttonRowTpl);
                soCtrl.ApplyModifiedPropertiesWithoutUndo();

                var leg = root.AddComponent<LegendPanel>();
                var soLeg = new SerializedObject(leg);
                soLeg.FindProperty("legendCard").objectReferenceValue = legendCard;
                soLeg.FindProperty("toggleButton").objectReferenceValue = toggleLegendBtn;
                soLeg.ApplyModifiedPropertiesWithoutUndo();

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                return prefab;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static void WireTemplates(SerializedProperty prop, GameObject slider, GameObject toggle,
            GameObject choice, UnityEngine.UI.Button seg, UnityEngine.UI.Button btn)
        {
            prop.FindPropertyRelative("sliderRowTemplate").objectReferenceValue = slider;
            prop.FindPropertyRelative("toggleRowTemplate").objectReferenceValue = toggle;
            prop.FindPropertyRelative("choiceRowTemplate").objectReferenceValue = choice;
            prop.FindPropertyRelative("choiceSegmentTemplate").objectReferenceValue = seg;
            prop.FindPropertyRelative("buttonRowTemplate").objectReferenceValue = btn;
        }

        static TMP_FontAsset EnsureCyrillicFont()
        {
            string assetPath = $"{FontDir}/SegoeUI_SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            string ttfDst = $"{FontDir}/segoeui.ttf";
            if (!File.Exists(ttfDst))
            {
                string winFont = @"C:\Windows\Fonts\segoeui.ttf";
                if (!File.Exists(winFont)) winFont = @"C:\Windows\Fonts\arial.ttf";
                if (File.Exists(winFont))
                {
                    File.Copy(winFont, ttfDst, true);
                    AssetDatabase.ImportAsset(ttfDst, ImportAssetOptions.ForceSynchronousImport);
                }
            }

            var osFont = AssetDatabase.LoadAssetAtPath<Font>(ttfDst);
            if (osFont == null)
                return TMP_Settings.defaultFontAsset;

            var sdf = TMP_FontAsset.CreateFontAsset(osFont, 36, 4, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            AssetDatabase.CreateAsset(sdf, assetPath);
            if (sdf.material != null)
            {
                sdf.material.name = "SegoeUI_SDF Material";
                AssetDatabase.AddObjectToAsset(sdf.material, sdf);
            }
            if (sdf.atlasTexture != null)
            {
                sdf.atlasTexture.name = "SegoeUI_SDF Atlas";
                AssetDatabase.AddObjectToAsset(sdf.atlasTexture, sdf);
            }
            EditorUtility.SetDirty(sdf);
            AssetDatabase.SaveAssets();
            return sdf;
        }

        static GameObject CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject CreatePanel(string name, Transform parent, Color bg, bool raycast)
        {
            var go = CreateRect(name, parent);
            var img = go.AddComponent<UnityEngine.UI.Image>();
            img.color = bg;
            img.raycastTarget = raycast;
            return go;
        }

        static GameObject CreateCard(string name, Transform parent, out Transform contentParent)
        {
            var go = CreatePanel(name, parent, UIPalette.CardBg, raycast: false);
            var vlg = go.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 8, 8);
            vlg.spacing = 5f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            contentParent = go.transform;
            return go;
        }

        static GameObject CreateVerticalContainer(string name, Transform parent, float spacing)
        {
            var go = CreateRect(name, parent);
            var vlg = go.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return go;
        }

        static TMP_Text CreateText(string name, Transform parent, string text, int size, FontStyles style, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var go = CreateRect(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (cachedFont != null) tmp.font = cachedFont;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        static void CreateHeader(string name, Transform parent, string title)
        {
            var txt = CreateText(name, parent, title, 13, FontStyles.Bold, UIPalette.TextPrimary);
            var line = CreatePanel("Divider", parent, UIPalette.Border, raycast: false);
            line.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 1f;
            _ = txt;
        }

        static GameObject CreateStatRow(Transform parent, string k1, string v1, out TMP_Text t1,
            string k2, string v2, out TMP_Text t2)
        {
            var row = CreateRect("StatRow", parent);
            var hlg = row.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var l1 = CreateText("K1", row.transform, k1, 12, FontStyles.Normal, UIPalette.TextSecondary);
            l1.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 66f;
            t1 = CreateText("V1", row.transform, v1, 12, FontStyles.Bold, UIPalette.TextPrimary);
            t1.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

            if (!string.IsNullOrEmpty(k2))
            {
                var l2 = CreateText("K2", row.transform, k2, 12, FontStyles.Normal, UIPalette.TextSecondary);
                l2.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 72f;
                t2 = CreateText("V2", row.transform, v2, 12, FontStyles.Bold, UIPalette.TextPrimary);
                t2.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            }
            else
            {
                t2 = null;
            }
            return row;
        }

        static UnityEngine.UI.Button CreateButton(string name, Transform parent, string label, Color bg, int fontSize, float width, float height)
        {
            var go = CreatePanel(name, parent, bg, raycast: true);
            var btn = go.AddComponent<UnityEngine.UI.Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;

            var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            if (width > 0f) le.preferredWidth = width;
            if (height > 0f) le.preferredHeight = height;

            var txt = CreateText("Label", go.transform, label, fontSize, FontStyles.Bold, UIPalette.TextPrimary, TextAlignmentOptions.Center);
            StretchFill(txt.rectTransform, 4f);
            return btn;
        }

        static UnityEngine.UI.Slider CreateSlider(string name, Transform parent, float width, float height, float min, float max, float val)
        {
            var res = new UnityEngine.UI.DefaultControls.Resources
            {
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd")
            };

            var go = UnityEngine.UI.DefaultControls.CreateSlider(res);
            go.name = name;
            go.transform.SetParent(parent, false);

            var le = go.AddComponent<UnityEngine.UI.LayoutElement>();
            if (width > 0f) le.preferredWidth = width;
            le.preferredHeight = height;

            var slider = go.GetComponent<UnityEngine.UI.Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = val;

            var bgImg = go.transform.Find("Background")?.GetComponent<UnityEngine.UI.Image>();
            if (bgImg != null) bgImg.color = new Color(0.10f, 0.11f, 0.13f, 1f);

            var fillImg = go.transform.Find("Fill Area/Fill")?.GetComponent<UnityEngine.UI.Image>();
            if (fillImg != null) fillImg.color = UIPalette.Accent;

            var handleImg = go.transform.Find("Handle Slide Area/Handle")?.GetComponent<UnityEngine.UI.Image>();
            if (handleImg != null) handleImg.color = UIPalette.TextPrimary;

            return slider;
        }

        static RectTransform CreateProgressBar(string name, Transform parent, float height, Color fillColor)
        {
            var bg = CreatePanel(name, parent, new Color(0.08f, 0.09f, 0.11f, 1f), raycast: false);
            bg.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = height;
            var fill = CreatePanel("Fill", bg.transform, fillColor, raycast: false);
            var rt = fill.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        static GameObject CreateScrollView(string name, Transform parent, out RectTransform scrollRt)
        {
            var scrollGo = CreateRect(name, parent);
            scrollRt = scrollGo.GetComponent<RectTransform>();
            var scroll = scrollGo.AddComponent<UnityEngine.UI.ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28f;

            var viewport = CreatePanel("Viewport", scrollGo.transform, new Color(0f, 0f, 0f, 0.01f), raycast: true);
            var vpRt = viewport.GetComponent<RectTransform>();
            StretchFill(vpRt, 0f);
            viewport.AddComponent<UnityEngine.UI.RectMask2D>();

            var content = CreateRect("Content", viewport.transform);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            var vlg = content.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            content.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit =
                UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = vpRt;
            scroll.content = cRt;
            return content;
        }

        static void CreateLegendSwatches(Transform parent)
        {
            var row = CreateRect("Swatches", parent);
            var hlg = row.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            AddSwatch(row.transform, new Color(0.20f, 0.82f, 0.32f), "Норма");
            AddSwatch(row.transform, new Color(0.92f, 0.82f, 0.18f), "Средне");
            AddSwatch(row.transform, new Color(0.90f, 0.22f, 0.18f), "Крит.");
        }

        static void AddSwatch(Transform parent, Color c, string text)
        {
            var box = CreatePanel("Box", parent, c, raycast: false);
            var le = box.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredWidth = 12f;
            le.preferredHeight = 12f;
            var lbl = CreateText("Lbl", parent, text, 11, FontStyles.Normal, UIPalette.TextSecondary);
            lbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 54f;
        }

        static GameObject CreateSliderRowTemplate(Transform parent)
        {
            var go = CreateRect("SliderRowTemplate", parent);
            go.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 38f;

            var lbl = CreateText("Label", go.transform, "Параметр", 12, FontStyles.Normal, UIPalette.TextPrimary);
            var lRt = lbl.rectTransform;
            lRt.anchorMin = new Vector2(0f, 0.5f);
            lRt.anchorMax = new Vector2(0.76f, 1f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;

            var val = CreateText("Value", go.transform, "0.00", 12, FontStyles.Bold, UIPalette.Accent, TextAlignmentOptions.MidlineRight);
            var vRt = val.rectTransform;
            vRt.anchorMin = new Vector2(0.76f, 0.5f);
            vRt.anchorMax = new Vector2(1f, 1f);
            vRt.offsetMin = Vector2.zero;
            vRt.offsetMax = Vector2.zero;

            var slider = CreateSlider("Slider", go.transform, 0f, 18f, 0f, 1f, 0.5f);
            Object.DestroyImmediate(slider.GetComponent<UnityEngine.UI.LayoutElement>());
            var sRt = slider.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 0.5f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            return go;
        }

        static GameObject CreateToggleRowTemplate(Transform parent)
        {
            var go = CreateRect("ToggleRowTemplate", parent);
            var hlg = go.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var lbl = CreateText("Label", go.transform, "Флаг", 12, FontStyles.Normal, UIPalette.TextPrimary);
            lbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            CreateButton("Button", go.transform, "ВКЛ", UIPalette.Accent, 12, 64f, 24f);
            return go;
        }

        static GameObject CreateChoiceRowTemplate(Transform parent, out UnityEngine.UI.Button segTemplate)
        {
            var go = CreateRect("ChoiceRowTemplate", parent);
            var vlg = go.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 3f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateText("Label", go.transform, "Режим", 12, FontStyles.Normal, UIPalette.TextPrimary);
            var group = CreateRect("Group", go.transform);
            var hlg = group.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;

            segTemplate = CreateButton("ChoiceSegmentTemplate", parent, "Опция", UIPalette.ButtonBg, 11, 0f, 26f);
            return go;
        }

        static GameObject CreateDoseRowTemplate(Transform parent)
        {
            var go = CreatePanel("DoseRowTemplate", parent, new Color(0.115f, 0.130f, 0.155f, 0.9f), raycast: false);
            var vlg = go.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.padding = new RectOffset(6, 6, 4, 4);
            vlg.spacing = 3f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var top = CreateRect("Top", go.transform);
            var hlg = top.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var nameTxt = CreateText("Name", top.transform, "Dosimeter", 12, FontStyles.Bold, UIPalette.TextPrimary);
            nameTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            var metaTxt = CreateText("Meta", top.transform, "0.0/10 (0.0/с)", 11, FontStyles.Normal, UIPalette.TextSecondary, TextAlignmentOptions.MidlineRight);
            metaTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 168f;

            var bg = CreatePanel("BarBg", go.transform, new Color(0.08f, 0.09f, 0.11f, 1f), raycast: false);
            bg.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 6f;
            var fill = CreatePanel("Fill", bg.transform, UIPalette.Accent, raycast: false);
            var fRt = fill.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = new Vector2(0f, 1f);
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            return go;
        }

        static void StretchFill(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }
    }
}

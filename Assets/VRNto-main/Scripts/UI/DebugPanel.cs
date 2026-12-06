using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NTO.Radiation
{
    public class DebugPanel : MonoBehaviour
    {
        [Header("Visibility")]
        [SerializeField] GameObject topBar;
        [SerializeField] GameObject telemetryCard;

        [Header("Scene Tabs")]
        [SerializeField] Transform sceneTabsContainer;
        [SerializeField] UnityEngine.UI.Button sceneTabTemplate;

        [Header("Transport Controls")]
        [SerializeField] UnityEngine.UI.Button pauseButton;
        [SerializeField] TMP_Text pauseLabel;
        [SerializeField] UnityEngine.UI.Image pauseImage;
        [SerializeField] UnityEngine.UI.Button speedDownButton;
        [SerializeField] UnityEngine.UI.Button speedUpButton;
        [SerializeField] UnityEngine.UI.Slider speedSlider;
        [SerializeField] TMP_Text speedLabel;
        [SerializeField] UnityEngine.UI.Button resetParticlesButton;
        [SerializeField] UnityEngine.UI.Button resetSceneButton;

        [Header("Telemetry Readouts")]
        [SerializeField] TMP_Text fpsText;
        [SerializeField] TMP_Text cpuGpuText;
        [SerializeField] TMP_Text coreStepText;
        [SerializeField] TMP_Text objectsText;
        [SerializeField] TMP_Text particlesText;
        [SerializeField] TMP_Text totalsText;
        [SerializeField] RectTransform particleBarFill;

        float fps;
        float cpuFrameMs;
        float gpuFrameMs;
        float cpuLoadPct;
        float gpuLoadPct;
        bool gpuHardwareMeasured;
        int frameCount;
        float fpsTimer;
        readonly FrameTiming[] timings = new FrameTiming[1];
        System.Diagnostics.Process currentProc;
        System.TimeSpan prevProcTime;
        double prevProcSampleTime;
        int processorCount;

        readonly List<UnityEngine.UI.Image> tabImages = new List<UnityEngine.UI.Image>(4);
        string[] cachedSceneTitles;
        int lastActiveScene = -1;
        bool lastPaused;
        float lastTimeScale = -1f;

        void Awake()
        {
            currentProc = System.Diagnostics.Process.GetCurrentProcess();
            prevProcTime = currentProc.TotalProcessorTime;
            prevProcSampleTime = Time.realtimeSinceStartupAsDouble;
            processorCount = Mathf.Max(1, SystemInfo.processorCount);

            if (pauseButton != null)
            {
                pauseButton.onClick.AddListener(() =>
                {
                    var sim = SimulationLocator.Current;
                    if (sim != null) sim.Paused = !sim.Paused;
                });
            }
            if (speedDownButton != null)
            {
                speedDownButton.onClick.AddListener(() =>
                {
                    var sim = SimulationLocator.Current;
                    if (sim != null) sim.TimeScale -= 0.25f;
                });
            }
            if (speedUpButton != null)
            {
                speedUpButton.onClick.AddListener(() =>
                {
                    var sim = SimulationLocator.Current;
                    if (sim != null) sim.TimeScale += 0.25f;
                });
            }
            if (speedSlider != null)
            {
                speedSlider.onValueChanged.AddListener(nv =>
                {
                    var sim = SimulationLocator.Current;
                    if (sim != null) sim.TimeScale = nv;
                });
            }
            if (resetParticlesButton != null)
                resetParticlesButton.onClick.AddListener(() => SimulationLocator.Current?.ResetSimulation());
            if (resetSceneButton != null)
                resetSceneButton.onClick.AddListener(() => SimulationEvents.RaiseResetSceneRequested());

            BuildSceneTabs();
        }

        void OnEnable()
        {
            if (topBar != null) topBar.SetActive(true);
            if (telemetryCard != null) telemetryCard.SetActive(true);
            lastActiveScene = -1;
        }

        void OnDisable()
        {
            if (topBar != null) topBar.SetActive(false);
            if (telemetryCard != null) telemetryCard.SetActive(false);
        }

        void Update()
        {
            FrameTimingManager.CaptureFrameTimings();
            uint count = FrameTimingManager.GetLatestTimings(1, timings);
            if (count > 0 && timings[0].gpuFrameTime > 0.0)
            {
                gpuFrameMs = (float)timings[0].gpuFrameTime;
                gpuHardwareMeasured = true;
            }

            frameCount++;
            fpsTimer += Time.unscaledDeltaTime;
            if (fpsTimer >= 0.2f)
            {
                fps = frameCount / fpsTimer;
                cpuFrameMs = (fpsTimer / frameCount) * 1000f;
                if (!gpuHardwareMeasured)
                {
                    var sim = SimulationLocator.Current;
                    float simMs = sim != null ? sim.LastStepMs : 0f;
                    gpuFrameMs = Mathf.Max(0.1f, cpuFrameMs - simMs);
                }

                double now = Time.realtimeSinceStartupAsDouble;
                double wall = now - prevProcSampleTime;
                if (currentProc != null && wall > 0.05)
                {
                    var curProc = currentProc.TotalProcessorTime;
                    double usedMs = (curProc - prevProcTime).TotalMilliseconds;
                    cpuLoadPct = Mathf.Clamp((float)(usedMs / (wall * 1000.0 * processorCount) * 100.0), 0f, 100f);
                    prevProcTime = curProc;
                    prevProcSampleTime = now;
                }
                gpuLoadPct = Mathf.Clamp((gpuFrameMs / 16.6667f) * 100f, 0f, 100f);

                frameCount = 0;
                fpsTimer = 0f;
                UpdateTelemetry();
            }

            UpdateControlsState();
        }

        void BuildSceneTabs()
        {
            if (sceneTabsContainer == null || sceneTabTemplate == null) return;
            for (int i = sceneTabsContainer.childCount - 1; i >= 0; i--)
            {
                var c = sceneTabsContainer.GetChild(i).gameObject;
                if (c != sceneTabTemplate.gameObject) Destroy(c);
            }
            tabImages.Clear();

            cachedSceneTitles = SceneCatalog.GetSceneTitles();
            for (int i = 0; i < cachedSceneTitles.Length; i++)
            {
                int idx = i;
                var btn = Instantiate(sceneTabTemplate, sceneTabsContainer, false);
                btn.gameObject.SetActive(true);
                var lbl = btn.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null) lbl.text = ShortSceneLabel(cachedSceneTitles[i], i);
                btn.onClick.AddListener(() => SceneCatalog.LoadScene(idx));
                tabImages.Add(btn.GetComponent<UnityEngine.UI.Image>());
            }
        }

        static string ShortSceneLabel(string fullTitle, int idx)
        {
            if (string.IsNullOrEmpty(fullTitle)) return $"Сцена {idx + 1}";
            int paren = fullTitle.IndexOf('(');
            return paren > 2 ? fullTitle.Substring(0, paren).TrimEnd() : fullTitle;
        }

        void UpdateControlsState()
        {
            int activeIdx = SceneManager.GetActiveScene().buildIndex;
            if (activeIdx != lastActiveScene)
            {
                lastActiveScene = activeIdx;
                for (int i = 0; i < tabImages.Count; i++)
                {
                    if (tabImages[i] != null)
                        tabImages[i].color = i == activeIdx ? UIPalette.Accent : UIPalette.ButtonBg;
                }
            }

            var sim = SimulationLocator.Current;
            if (sim == null) return;

            if (sim.Paused != lastPaused)
            {
                lastPaused = sim.Paused;
                if (pauseLabel != null) pauseLabel.text = sim.Paused ? "Продолжить [P]" : "Пауза [P]";
                if (pauseImage != null) pauseImage.color = sim.Paused ? UIPalette.Warn : UIPalette.Accent;
            }

            if (speedSlider != null)
            {
                if (!Mathf.Approximately(speedSlider.minValue, sim.MinTimeScale))
                    speedSlider.minValue = sim.MinTimeScale;
                if (!Mathf.Approximately(speedSlider.maxValue, sim.MaxTimeScale))
                    speedSlider.maxValue = sim.MaxTimeScale;
                if (!Mathf.Approximately(speedSlider.value, sim.TimeScale))
                    speedSlider.SetValueWithoutNotify(sim.TimeScale);
            }

            if (speedLabel != null && !Mathf.Approximately(lastTimeScale, sim.TimeScale))
            {
                lastTimeScale = sim.TimeScale;
                speedLabel.text = $"{sim.TimeScale:F2}×";
            }
        }

        void UpdateTelemetry()
        {
            if (fpsText != null) fpsText.text = $"{fps:F0}";
            if (cpuGpuText != null)
            {
                string tag = gpuHardwareMeasured ? "" : "*";
                cpuGpuText.text = $"{cpuLoadPct:F0}% ({cpuFrameMs:F1}) / {gpuLoadPct:F0}% ({gpuFrameMs:F1}{tag})";
            }

            var sim = SimulationLocator.Current;
            if (sim == null)
            {
                if (coreStepText != null) coreStepText.text = "—";
                if (objectsText != null) objectsText.text = "—";
                if (particlesText != null) particlesText.text = "Ядро не найдено";
                return;
            }

            if (coreStepText != null) coreStepText.text = $"{sim.LastStepMs:F2} мс";
            if (objectsText != null) objectsText.text = $"{sim.SimulatedObjects} ({sim.RegisteredObjects}+{sim.ActiveSources})";
            if (particlesText != null) particlesText.text = $"{sim.ActiveParticles} / {sim.Capacity}";
            if (totalsText != null)
                totalsText.text = $"Испущено: {sim.EmittedTotal}  |  Погл.: {sim.AbsorbedTotal}  |  Расп.: {sim.ExpiredTotal}";
            if (particleBarFill != null)
            {
                float ratio = sim.Capacity > 0 ? Mathf.Clamp01((float)sim.ActiveParticles / sim.Capacity) : 0f;
                particleBarFill.anchorMax = new Vector2(ratio, 1f);
            }
        }
    }
}

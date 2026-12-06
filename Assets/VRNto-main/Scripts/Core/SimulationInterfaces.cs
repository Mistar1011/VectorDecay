using System;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace NTO.Radiation
{
    public interface ISimulation
    {
        bool Paused { get; set; }
        float TimeScale { get; set; }
        float MinTimeScale { get; }
        float MaxTimeScale { get; }

        int ActiveParticles { get; }
        int Capacity { get; }
        int EmittedTotal { get; }
        int AbsorbedTotal { get; }
        int ExpiredTotal { get; }
        int RegisteredObjects { get; }
        int ActiveSources { get; }
        int SimulatedObjects { get; }
        float LastStepMs { get; }

        IReadOnlyList<IDoseReadout> DoseReadouts { get; }
        IReadOnlyList<IRadiationSource> Sources { get; }

        void ResetSimulation();
        event Action OnSimulationReset;
    }

    public interface IDoseReadout
    {
        string ReadoutName { get; }
        float Dose { get; }
        float DoseRate { get; }
        float Threshold { get; }
        UnityEngine.Color ReadoutColor { get; }
        string Status { get; }
        bool ShowInMonitor { get; }
    }

    public interface IEditable
    {
        string DisplayName { get; }
        void CollectProperties(List<EditableProperty> props);
    }

    public interface IDeletable
    {
        bool CanDelete { get; }
        void Delete();
    }

    public interface ISandboxCatalog
    {
        IReadOnlyList<string> ItemNames { get; }
        void SpawnItem(int index);
    }

    public interface IIgnoreSelectionOutline { }

    public enum EditableKind { Slider, Button, Choice, Toggle }

    public sealed class EditableProperty
    {
        public EditableKind Kind;
        public string Label;
        public float Min, Max;
        public string[] Options;
        public Func<float> Get;
        public Action<float> Set;
        public Action Invoke;

        public static EditableProperty Slider(string label, float min, float max, Func<float> get, Action<float> set) =>
            new EditableProperty { Kind = EditableKind.Slider, Label = label, Min = min, Max = max, Get = get, Set = set };

        public static EditableProperty Button(string label, Action action) =>
            new EditableProperty { Kind = EditableKind.Button, Label = label, Invoke = action };

        public static EditableProperty Choice(string label, string[] options, Func<float> get, Action<float> set) =>
            new EditableProperty { Kind = EditableKind.Choice, Label = label, Options = options, Get = get, Set = set };

        public static EditableProperty Toggle(string label, Func<float> get, Action<float> set) =>
            new EditableProperty { Kind = EditableKind.Toggle, Label = label, Get = get, Set = set };
    }

    public static class SimulationLocator
    {
        public static ISimulation Current { get; set; }
    }

    public static class SceneCatalog
    {
        static readonly string[] PresetTitles =
        {
            "1. Затухание (бетонные блоки)",
            "2. Зеркало, коробка и 3 магнита",
            "3. Вторичная эмиссия (графит)",
            "4. Реакторный зал (песочница)"
        };

        public static string[] GetSceneTitles()
        {
            int n = SceneManager.sceneCountInBuildSettings;
            var titles = new string[n];
            for (int i = 0; i < n; i++)
            {
                if (i < PresetTitles.Length)
                {
                    titles[i] = PresetTitles[i];
                }
                else
                {
                    string path = SceneUtility.GetScenePathByBuildIndex(i);
                    titles[i] = string.IsNullOrEmpty(path)
                        ? $"Сцена {i + 1}"
                        : $"{i + 1}. {System.IO.Path.GetFileNameWithoutExtension(path)}";
                }
            }
            return titles;
        }

        public static void LoadScene(int index)
        {
            if (index >= 0 && index < SceneManager.sceneCountInBuildSettings)
                SceneManager.LoadScene(index);
        }
    }

    public static class SimulationEvents
    {
        public static event Action<IEditable> SelectionChanged;
        public static event Action<int> SceneBuilt;
        public static event Action<string> SecondaryActivated;
        public static event Action ResetSceneRequested;

        public static IEditable PrimaryEmitter { get; set; }
        public static IEditable DosimeterGrid { get; set; }
        public static ISandboxCatalog SandboxCatalog { get; set; }

        public static void RaiseSelectionChanged(IEditable e) => SelectionChanged?.Invoke(e);
        public static void RaiseSceneBuilt(int scenario) => SceneBuilt?.Invoke(scenario);
        public static void RaiseSecondaryActivated(string name) => SecondaryActivated?.Invoke(name);
        public static void RaiseResetSceneRequested() => ResetSceneRequested?.Invoke();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            SelectionChanged = null;
            SceneBuilt = null;
            SecondaryActivated = null;
            ResetSceneRequested = null;
            PrimaryEmitter = null;
            DosimeterGrid = null;
            SandboxCatalog = null;
            SimulationLocator.Current = null;
        }
    }
}

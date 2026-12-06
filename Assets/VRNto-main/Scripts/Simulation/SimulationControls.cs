using UnityEngine;
using UnityEngine.SceneManagement;

namespace NTO.Radiation
{
    public class SimulationControls : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] float timeScaleStep = 0.25f;

        void Update()
        {
            var sim = SimulationLocator.Current;
            if (sim != null)
            {
                if (Input.GetKeyDown(KeyCode.P)) sim.Paused = !sim.Paused;
                if (Input.GetKeyDown(KeyCode.R)) sim.ResetSimulation();
                if (Input.GetKeyDown(KeyCode.LeftBracket)) sim.TimeScale -= timeScaleStep;
                if (Input.GetKeyDown(KeyCode.RightBracket)) sim.TimeScale += timeScaleStep;
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) LoadScene(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) LoadScene(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) LoadScene(2);
            if (Input.GetKeyDown(KeyCode.Alpha4)) LoadScene(3);
        }

        public static void LoadScene(int index)
        {
            if (index >= 0 && index < SceneManager.sceneCountInBuildSettings)
                SceneManager.LoadScene(index);
        }

        public static string[] FindSceneNames()
        {
            int n = SceneManager.sceneCountInBuildSettings;
            var names = new string[n];
            for (int i = 0; i < n; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                names[i] = string.IsNullOrEmpty(path)
                    ? $"Scene {i + 1}"
                    : System.IO.Path.GetFileNameWithoutExtension(path);
            }
            return names;
        }
    }
}

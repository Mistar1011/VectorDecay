using UnityEngine;
using UnityEngine.SceneManagement;

namespace NTO.Radiation
{
    public class SceneBuilder : MonoBehaviour
    {
        [SerializeField] bool buildOnStart = false;
        [SerializeField] int scenarioIndex = -1;

        [ContextMenu("Build Scene 1: Attenuation")]
        public void BuildScene1() { ClearScene(); BuildScenario(0); }
        [ContextMenu("Build Scene 2: Mirror and Magnets")]
        public void BuildScene2() { ClearScene(); BuildScenario(1); }
        [ContextMenu("Build Scene 3: Secondary Emission")]
        public void BuildScene3() { ClearScene(); BuildScenario(2); }
        [ContextMenu("Build Scene 4: Reactor Hall")]
        public void BuildScene4() { ClearScene(); BuildScenario(3); }

        bool built;

        void Start()
        {
            if (!buildOnStart || built) return;
            built = true;
            int idx = scenarioIndex >= 0 ? scenarioIndex : SceneManager.GetActiveScene().buildIndex;
            BuildScenario(idx);
        }

        public void BuildScenario(int idx)
        {
            ClearScene();
            switch (idx)
            {
                case 0: BuildAbsorptionScene(); break;
                case 1: BuildMirrorScene(); break;
                case 2: BuildSecondaryScene(); break;
                case 3: BuildReactorShowcaseScene(); break;
                default: BuildAbsorptionScene(); break;
            }
            Physics.SyncTransforms();
            var field = FindAnyObjectByType<DosimeterField>();
            if (field != null) field.Rebuild();
            SimulationEvents.RaiseSceneBuilt(idx);
        }

        void BuildAbsorptionScene()
        {
            PositionCamera(new Vector3(0f, 11.5f, -12.5f), new Vector3(0f, 1.0f, 0.5f));
            EquipmentFactory.BuildEnvironment();

            EquipmentFactory.CreateEmitter(new Vector3(0f, 1.2f, -5.5f), new Vector3(0f, 1.2f, -2.5f),
                EmissionMode.Cone, 900f, 7f, 28f, 5f, ParticleCharge.Positive);

            EquipmentFactory.CreateAbsorber("Barrier_Thin_0.2m", new Vector3(-2.4f, 1.0f, -0.2f), 1.8f, 2.0f, 0.2f);
            EquipmentFactory.CreateAbsorber("Barrier_Med_0.65m", new Vector3(0.0f, 1.0f, -0.2f), 1.8f, 2.0f, 0.65f);
            EquipmentFactory.CreateAbsorber("Barrier_Thick_1.6m", new Vector3(2.4f, 1.0f, -0.2f), 1.8f, 2.0f, 1.6f);

            EquipmentFactory.CreateBlocker("Lead_Blocker", new Vector3(-5.2f, 1.0f, -1.5f), 1.5f, 2.0f, 0.35f);

            EquipmentFactory.CreateDosimeter("Dosimeter_Thin", new Vector3(-2.4f, 1.2f, 2.2f), 0.36f, 25f, true, true);
            EquipmentFactory.CreateDosimeter("Dosimeter_Med", new Vector3(0.0f, 1.2f, 2.2f), 0.36f, 25f, true, true);
            EquipmentFactory.CreateDosimeter("Dosimeter_Thick", new Vector3(2.4f, 1.2f, 2.2f), 0.36f, 25f, true, true);

            CreateDosimeterField(25, 0.22f, 2.5f, 1.2f, new Vector2(10f, 10f));
        }

        void BuildMirrorScene()
        {
            PositionCamera(new Vector3(0f, 12.5f, -11.5f), new Vector3(0f, 1.0f, 1.0f));
            EquipmentFactory.BuildEnvironment();

            EquipmentFactory.CreateEmitter(new Vector3(-5.0f, 1.2f, -2.0f), new Vector3(-2.5f, 1.2f, -2.0f),
                EmissionMode.Ray, 500f, 8f, 3f, 6f, ParticleCharge.Positive);

            EquipmentFactory.CreateMirror("Mirror45", new Vector3(0.0f, 1.2f, -2.0f), Quaternion.Euler(0f, -45f, 0f));

            EquipmentFactory.CreateMagnet("Magnet_1_Active", new Vector3(0.0f, 0.0f, 1.2f), 2.6f, Vector3.down);

            var boxPos = new Vector3(2.6f, 1.2f, 4.2f);
            EquipmentFactory.CreateClosedBoxWithWindow("ClosedBox", boxPos, Quaternion.Euler(0f, 45f, 0f));
            EquipmentFactory.CreateDosimeter("Box_InnerDosimeter", boxPos, 0.32f, 20f, true, true);

            EquipmentFactory.CreateMagnet("Magnet_2_Reserve", new Vector3(-4.8f, 0.0f, 3.2f), 2.6f, Vector3.up);
            EquipmentFactory.CreateMagnet("Magnet_3_Reserve", new Vector3(5.5f, 0.0f, -2.0f), 2.6f, Vector3.up);

            CreateDosimeterField(20, 0.20f, 2.8f, 1.2f, new Vector2(10f, 10f));
        }

        void BuildSecondaryScene()
        {
            PositionCamera(new Vector3(0f, 11.5f, -12.0f), new Vector3(0f, 1.0f, -0.5f));
            EquipmentFactory.BuildEnvironment();

            EquipmentFactory.CreateEmitter(new Vector3(0f, 1.2f, -6.0f), new Vector3(0f, 1.2f, -4.4f),
                EmissionMode.Cone, 650f, 7f, 7f, 6f, ParticleCharge.Neutral);

            EquipmentFactory.CreateModerator("ModeratorZone", new Vector3(0f, 1.2f, -3.0f), new Vector3(2.4f, 2.2f, 1.4f), 3.0f);
            EquipmentFactory.CreateSecondarySource("GraphiteRod", Vector3.zero);

            EquipmentFactory.CreateDosimeter("Dosimeter_Left", new Vector3(-2.5f, 1.2f, 0f), 0.32f, 12f, true, true);
            EquipmentFactory.CreateDosimeter("Dosimeter_Right", new Vector3(2.5f, 1.2f, 0f), 0.32f, 12f, true, true);
            EquipmentFactory.CreateDosimeter("Dosimeter_BackL", new Vector3(-1.8f, 1.2f, 2.0f), 0.32f, 12f, true, true);
            EquipmentFactory.CreateDosimeter("Dosimeter_BackR", new Vector3(1.8f, 1.2f, 2.0f), 0.32f, 12f, true, true);

            CreateDosimeterField(24, 0.22f, 2.5f, 1.2f, new Vector2(10f, 10f));
        }

        void BuildReactorShowcaseScene()
        {
            PositionCamera(new Vector3(0f, 10.5f, -11.5f), new Vector3(0f, 1.2f, -0.5f));
            EquipmentFactory.BuildEnvironment();

            EquipmentFactory.CreateEmitter(new Vector3(0f, 1.3f, -0.5f), new Vector3(0f, 1.3f, 2.0f),
                EmissionMode.Isotropic, 800f, 6.5f, 25f, 5f, ParticleCharge.Positive);

            EquipmentFactory.CreateMirror("Mirror", new Vector3(-3.2f, 1.2f, -0.5f), Quaternion.Euler(0f, 45f, 0f));
            EquipmentFactory.CreateMagnet("Magnet", new Vector3(3.0f, 0f, -0.5f), 2.8f, Vector3.down);
            EquipmentFactory.CreateAbsorber("Barrier", new Vector3(0f, 1.0f, 2.8f), 2.0f, 2.0f, 0.45f);
            EquipmentFactory.CreateBlocker("Lead_Blocker", new Vector3(-3.2f, 1.0f, -3.2f), 1.6f, 2.0f, 0.35f);
            EquipmentFactory.CreateModerator("ModeratorZone", new Vector3(3.0f, 1.2f, -3.2f), new Vector3(2.2f, 2.0f, 1.4f), 3.0f);
            EquipmentFactory.CreateSecondarySource("SecondaryCore", new Vector3(0f, 0f, -3.6f));

            EquipmentFactory.CreateDosimeter("Dosimeter_Front", new Vector3(0f, 1.2f, 4.4f), 0.34f, 20f, true, true);
            EquipmentFactory.CreateDosimeter("Dosimeter_Side", new Vector3(-3.2f, 1.2f, 2.4f), 0.34f, 20f, true, true);

            CreateDosimeterField(20, 0.22f, 2.6f, 1.2f, new Vector2(10f, 10f));
        }

        void PositionCamera(Vector3 pos, Vector3 lookAt)
        {
            var cam = Camera.main;
            if (cam == null) return;
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt);
        }

        void CreateDosimeterField(int count, float radius, float spacing, float height, Vector2 extents)
        {
            var go = new GameObject("DosimeterField");
            var field = go.AddComponent<DosimeterField>();
            field.Configure(count, radius, spacing, height, extents);
            SimulationEvents.DosimeterGrid = field;
        }

        void ClearScene()
        {
            var roots = SceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var go in roots)
            {
                var ro = go.GetComponent<RadiationObject>();
                bool isSpawned = ro != null && ro.RuntimeSpawned;
                if (isSpawned || go.name == "Floor" || go.name == "Environment" || go.name == "Emitter" ||
                    go.name == "AimTarget" || go.name == "DosimeterField" || go.name == "ClosedBox" ||
                    go.name == "GraphiteRod" || go.name == "SecondaryCore" || go.name == "ModeratorZone" ||
                    go.name == "Lead_Blocker" || go.name == "Mirror45" || go.name == "Mirror" ||
                    go.name == "Magnet" || go.name == "Barrier" ||
                    go.name.StartsWith("Barrier_") || go.name.StartsWith("Dosimeter") ||
                    go.name.StartsWith("Box_Inner") || go.name.StartsWith("Magnet_") ||
                    go.name.StartsWith("DoseIndicator_"))
                {
                    go.SetActive(false);
                    DestroyImmediateIfEdit(go);
                }
            }
        }

        static void DestroyImmediateIfEdit(GameObject go)
        {
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }
    }
}

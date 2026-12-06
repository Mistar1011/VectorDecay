using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NTO.Radiation.Editor
{
    public static class ProjectAutoSetup
    {
        const string ResDir = "Assets/VRNto-main/Resources/NTO";

        public static void BuildAll()
        {
            Directory.CreateDirectory(ResDir);
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var particleMat = EnsureMaterial($"{ResDir}/NTO_Particle.mat", "NTO/RadiationParticle", m =>
            {
                m.enableInstancing = true;
                m.SetFloat("_Emission", 2.2f);
            });
            var outlineMat = EnsureMaterial($"{ResDir}/NTO_Outline.mat", "NTO/Outline", m =>
            {
                m.SetColor("_OutlineColor", new Color(0.2f, 0.9f, 1f, 1f));
                m.SetFloat("_OutlineWidth", 0.03f);
            });
            EnsureMaterial($"{ResDir}/NTO_Zone.mat", "NTO/ZoneVolume", m =>
            {
                m.SetColor("_BaseColor", new Color(0.25f, 0.75f, 1f, 0.14f));
            });
            EnsureMaterial($"{ResDir}/NTO_Glow.mat", "NTO/AdditiveGlow", m =>
            {
                m.SetColor("_GlowColor", new Color(1f, 0.3f, 0.15f, 1f));
                m.SetFloat("_Intensity", 3f);
            });

            EnsureArtCatalog();
            var canvasPrefab = CanvasPrefabBuilder.EnsureCanvasPrefab();

            var volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");

            string[] scenePaths =
            {
                "Assets/Scenes/Scene1_Attenuation.unity",
                "Assets/Scenes/Scene2_MirrorMagnets.unity",
                "Assets/Scenes/Scene3_SecondaryEmission.unity",
                "Assets/Scenes/Reactor.unity"
            };

            for (int i = 0; i < scenePaths.Length; i++)
                CreateScene(scenePaths[i], i, particleMat, outlineMat, volumeProfile, canvasPrefab);

            var buildScenes = new List<EditorBuildSettingsScene>();
            foreach (var p in scenePaths)
                buildScenes.Add(new EditorBuildSettingsScene(p, true));
            EditorBuildSettings.scenes = buildScenes.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            RunSanityCheck();
            EditorSceneManager.OpenScene(scenePaths[0], OpenSceneMode.Single);
            Debug.Log("Сцены и ассеты собраны.");
        }

        static ArtCatalog EnsureArtCatalog()
        {
            string path = $"{ResDir}/ArtCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<ArtCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ArtCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            catalog.corePrefab = RequireAsset<GameObject>("Assets/mats/Prefabs/Core.prefab");
            catalog.dosimeterPrefab = RequireAsset<GameObject>("Assets/mats/Prefabs/Dozimetr.prefab");
            catalog.magnetPrefab = RequireAsset<GameObject>("Assets/mats/Prefabs/Magnet.prefab");
            catalog.mirrorPrefab = RequireAsset<GameObject>("Assets/mats/Prefabs/Mirror.prefab");
            catalog.wallPillarPrefab = RequireAsset<GameObject>("Assets/mats/Prefabs/WallPillar.prefab");
            catalog.secondaryCorePrefab = RequireAsset<GameObject>("Assets/mats/Prefabs/RadiationAbsorber.prefab");
            catalog.roomBasePrefab = RequireAsset<GameObject>("Assets/mats/Prefabs/Base.prefab");
            catalog.hexPillarsPrefab = RequireAsset<GameObject>("Assets/mats/Prefabs/Pillars.prefab");

            catalog.wallPillarMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/mats/wlplr.mat");
            catalog.absorberMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/mats/absrbr.mat");
            catalog.energyFieldMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/mats/ShaderTest 1/Ah.mat");
            catalog.glassShieldMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/mats/ShaderTest 1/ahhh.mat");
            catalog.mirrorMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/mats/mira.mat");
            catalog.magnetMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/mats/mgnr.mat");
            catalog.dosimeterGlowMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/mats/New Material 1.mat");
            if (catalog.dosimeterGlowMaterial != null && catalog.dosimeterGlowMaterial.HasProperty("_UseEmission"))
            {
                catalog.dosimeterGlowMaterial.SetFloat("_UseEmission", 1f);
                EditorUtility.SetDirty(catalog.dosimeterGlowMaterial);
            }

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        static T RequireAsset<T>(string assetPath) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset == null)
                throw new InvalidOperationException($"Required art asset not found: {assetPath}");
            return asset;
        }

        static Material EnsureMaterial(string path, string shaderName, Action<Material> configure)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null)
                throw new InvalidOperationException($"Shader not found: {shaderName}");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                configure?.Invoke(mat);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
                configure?.Invoke(mat);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        static void CreateScene(string path, int scenarioIndex, Material particleMat, Material outlineMat,
            VolumeProfile volumeProfile, GameObject canvasPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGO = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGO.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.11f, 1f);
            cam.fieldOfView = 55f;
            camGO.AddComponent<AudioListener>();
            var camData = camGO.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camGO.transform.position = new Vector3(0f, 11.5f, -12.5f);
            camGO.transform.LookAt(new Vector3(0f, 1f, 0f));

            var lightGO = new GameObject("Directional Light");
            var light = lightGO.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.8f;
            light.color = new Color(1f, 0.97f, 0.92f);
            light.shadows = LightShadows.Soft;
            lightGO.AddComponent<UniversalAdditionalLightData>();
            lightGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            if (volumeProfile != null)
            {
                var volGO = new GameObject("Global Volume");
                var vol = volGO.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.sharedProfile = volumeProfile;
            }

            var simGO = new GameObject("SimulationCore");
            var manager = simGO.AddComponent<RadiationManager>();
            var soMgr = new SerializedObject(manager);
            soMgr.FindProperty("collisionMask").intValue = ~(1 << 2);
            soMgr.FindProperty("particleMaterial").objectReferenceValue = particleMat;
            soMgr.ApplyModifiedPropertiesWithoutUndo();

            var setupGO = new GameObject("SceneSetup");
            var builder = setupGO.AddComponent<SceneBuilder>();
            var soBld = new SerializedObject(builder);
            soBld.FindProperty("buildOnStart").boolValue = false;
            soBld.FindProperty("scenarioIndex").intValue = scenarioIndex;
            soBld.ApplyModifiedPropertiesWithoutUndo();

            var sel = setupGO.AddComponent<SelectionController>();
            var soSel = new SerializedObject(sel);
            soSel.FindProperty("cam").objectReferenceValue = cam;
            soSel.FindProperty("outlineMaterial").objectReferenceValue = outlineMat;
            soSel.FindProperty("draggableMask").intValue = ~(1 << 2);
            soSel.ApplyModifiedPropertiesWithoutUndo();

            setupGO.AddComponent<SimulationControls>();
            setupGO.AddComponent<SandboxSpawner>();
            var reset = setupGO.AddComponent<SceneResetController>();
            var soRst = new SerializedObject(reset);
            soRst.FindProperty("demoCamera").objectReferenceValue = cam;
            soRst.ApplyModifiedPropertiesWithoutUndo();

            builder.BuildScenario(scenarioIndex);

            var canvasInst = PrefabUtility.InstantiatePrefab(canvasPrefab, scene) as GameObject;
            if (canvasInst != null) canvasInst.name = "SimulationCanvas";

            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
        }

        static void RunSanityCheck()
        {
            UnityEngine.Random.InitState(42);

            var uiRefs = typeof(DebugPanel).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();
            if (uiRefs.Contains("NTO.Radiation.Simulation") || uiRefs.Contains("NTO.Radiation.Art"))
                throw new InvalidOperationException("Assembly isolation failed: UI references Simulation or Art!");
            var canvasAsset = AssetDatabase.LoadAssetAtPath<GameObject>(CanvasPrefabBuilder.PrefabPath);
            if (canvasAsset == null || canvasAsset.GetComponent<Canvas>() == null)
                throw new InvalidOperationException("Missing SimulationCanvas.prefab!");

            float l1 = EmissionMath.SampleLifetime(5f);
            float l2 = EmissionMath.SampleLifetime(5f);
            float l3 = EmissionMath.SampleLifetime(5f);
            if (Mathf.Approximately(l1, l2) && Mathf.Approximately(l2, l3))
                throw new InvalidOperationException("Particle lifetime appeared static!");

            using (var core = new ParticleCore(64, ~(1 << 2)))
            {
                core.Spawn(Vector3.zero, Vector3.forward, 10f, 1f, 5f, 0f, inverseSquareEnergy: true);
                for (int s = 0; s < 40; s++) core.Step(0.02f, null);
                float e8 = core.GetEnergy(0);
                if (e8 >= 0.3f)
                    throw new InvalidOperationException($"Ray inverse-square check failed: E(8m)={e8}");
            }

            var blockGO = new GameObject("_TempAbsorber");
            blockGO.transform.position = new Vector3(0f, 0f, 2f);
            var absBox = blockGO.AddComponent<BoxCollider>();
            absBox.isTrigger = true;
            absBox.size = new Vector3(4f, 4f, 1.0f);
            Physics.SyncTransforms();

            float muRho = 1.2f;
            float expected = Mathf.Exp(-muRho * 1.0f);
            int total = 2000;
            using (var core = new ParticleCore(total, ~(1 << 2)))
            {
                core.AddAbsorber(new ParticleCore.AbsorberZone(blockGO.transform, absBox.center, absBox.size * 0.5f, muRho));
                for (int i = 0; i < total; i++)
                    core.Spawn(new Vector3(0f, 0f, 0.5f), Vector3.forward, 10f, 1f, 5f, 0f);
                for (int s = 0; s < 15; s++) core.Step(0.02f, null);
                float actual = core.Count / (float)total;
                if (Mathf.Abs(actual - expected) > 0.06f)
                    throw new InvalidOperationException($"Beer-Lambert check failed: actual={actual:F3}, expected={expected:F3}");
            }
            UnityEngine.Object.DestroyImmediate(blockGO);

            var mirrorGO = new GameObject("_TempMirror");
            mirrorGO.transform.position = new Vector3(1f, 0f, 0f);
            mirrorGO.transform.rotation = Quaternion.Euler(0f, -45f, 0f);
            var mCol = mirrorGO.AddComponent<BoxCollider>();
            mCol.size = new Vector3(2f, 2f, 0.1f);
            var refl = mirrorGO.AddComponent<RadiationReflector>();
            refl.Reflectivity = 1f;
            Physics.SyncTransforms();

            var targets = new Dictionary<Collider, IRadiationTarget> { { mCol, refl } };
            using (var core = new ParticleCore(32, ~(1 << 2)))
            {
                core.Spawn(Vector3.zero, Vector3.right, 10f, 1f, 5f, 0f);
                for (int s = 0; s < 10; s++) core.Step(0.02f, targets);
                Vector3 dir = core.GetVelocity(0).normalized;
                if (dir.z < 0.95f || Mathf.Abs(dir.x) > 0.05f)
                    throw new InvalidOperationException($"Mirror reflection check failed: dir={dir}");
            }
            UnityEngine.Object.DestroyImmediate(mirrorGO);

            var magGO = new GameObject("_TempSanityMagnet");
            var magBox = magGO.AddComponent<BoxCollider>();
            magBox.isTrigger = true;
            magBox.size = new Vector3(4f, 4f, 4f);
            Physics.SyncTransforms();

            using (var core = new ParticleCore(32, ~(1 << 2)))
            {
                core.AddMagnet(new ParticleCore.MagnetZone(magBox, Vector3.down * 3f));
                core.Spawn(Vector3.zero, Vector3.forward, 8f, 1f, 5f, 1f);
                core.Step(0.02f, null);
                Vector3 v = core.GetVelocity(0);
                if (v.x <= 0.01f || Mathf.Abs(v.magnitude - 8f) > 0.01f)
                    throw new InvalidOperationException($"Lorentz deflection check failed: v={v}");
            }
            UnityEngine.Object.DestroyImmediate(magGO);

            var wallGO = new GameObject("_TempWall");
            wallGO.transform.position = new Vector3(0f, 0f, 3f);
            var wCol = wallGO.AddComponent<BoxCollider>();
            wCol.size = new Vector3(4f, 4f, 0.2f);
            var blocker = wallGO.AddComponent<RadiationBlocker>();
            Physics.SyncTransforms();

            int dmHits = 0;
            var wallTargets = new Dictionary<Collider, IRadiationTarget> { { wCol, blocker } };
            using (var core = new ParticleCore(32, ~(1 << 2)))
            {
                core.AddDosimeter(new ParticleCore.DosimeterZone(new Vector3(0f, 0f, 1.5f), 0.4f, _ => dmHits++));
                core.Spawn(Vector3.zero, Vector3.forward, 10f, 1f, 5f, 0f);
                for (int s = 0; s < 25; s++) core.Step(0.02f, wallTargets);
                if (dmHits != 1 || core.Count != 0)
                    throw new InvalidOperationException($"Dosimeter+Blocker check failed: hits={dmHits}, alive={core.Count}");
            }
            UnityEngine.Object.DestroyImmediate(wallGO);

            var art = ArtCatalog.Load();
            if (art == null || art.corePrefab == null || art.dosimeterPrefab == null || art.magnetPrefab == null ||
                art.mirrorPrefab == null || art.wallPillarPrefab == null || art.secondaryCorePrefab == null ||
                art.roomBasePrefab == null || art.hexPillarsPrefab == null)
                throw new InvalidOperationException("ArtCatalog is incomplete!");

            var tempScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EquipmentFactory.BuildEnvironment();
            EquipmentFactory.CreateEmitter(new Vector3(0f, 1.2f, -4f), Vector3.zero, EmissionMode.Cone, 100f, 5f, 15f, 4f, ParticleCharge.Positive);
            EquipmentFactory.CreateDosimeter("T_Dm", new Vector3(0f, 1.2f, 2f), 0.35f, 10f, false, false);
            EquipmentFactory.CreateMirror("T_Mir", new Vector3(2f, 1.2f, 0f), Quaternion.identity);
            EquipmentFactory.CreateMagnet("T_Mag", new Vector3(-2f, 0f, 0f), 2f, Vector3.up);
            EquipmentFactory.CreateAbsorber("T_Abs", new Vector3(0f, 1f, 0f), 1.6f, 2f, 0.5f);
            EquipmentFactory.CreateBlocker("T_Blk", new Vector3(4f, 1f, 0f), 1.5f, 2f, 0.35f);
            EquipmentFactory.CreateSecondarySource("T_Sec", new Vector3(-4f, 0f, 0f));

            foreach (var mf in UnityEngine.Object.FindObjectsByType<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                string mp = AssetDatabase.GetAssetPath(mf.sharedMesh);
                if (mp == "Library/unity default resources")
                    throw new InvalidOperationException($"Forbidden Unity primitive mesh found on {mf.gameObject.name}: {mf.sharedMesh.name}");
            }
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
}

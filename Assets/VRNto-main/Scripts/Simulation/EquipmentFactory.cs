using UnityEngine;

namespace NTO.Radiation
{
    public static class EquipmentFactory
    {
        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform)
                SetLayerRecursive(c.gameObject, layer);
        }

        static Bounds MeasureBounds(GameObject root)
        {
            var rends = root.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) return new Bounds(root.transform.position, Vector3.one);
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
            return b;
        }

        public static GameObject InstantiateFitted(GameObject prefab, Transform parent,
            Vector3 targetSize, bool uniform, bool bottomAtZero)
        {
            var inst = Object.Instantiate(prefab, Vector3.zero, Quaternion.identity);
            inst.name = prefab.name;

            Bounds b = MeasureBounds(inst);
            Vector3 sz = new Vector3(
                Mathf.Max(1e-4f, b.size.x),
                Mathf.Max(1e-4f, b.size.y),
                Mathf.Max(1e-4f, b.size.z));

            Vector3 ratio = new Vector3(targetSize.x / sz.x, targetSize.y / sz.y, targetSize.z / sz.z);
            if (uniform)
            {
                float k = Mathf.Min(ratio.x, Mathf.Min(ratio.y, ratio.z));
                inst.transform.localScale *= k;
            }
            else
            {
                Vector3 ls = inst.transform.localScale;
                inst.transform.localScale = new Vector3(ls.x * ratio.x, ls.y * ratio.y, ls.z * ratio.z);
            }

            Physics.SyncTransforms();
            b = MeasureBounds(inst);
            Vector3 anchorWorld = bottomAtZero ? new Vector3(b.center.x, b.min.y, b.center.z) : b.center;
            Vector3 offset = inst.transform.position - anchorWorld;

            inst.transform.SetParent(parent, false);
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localPosition = offset;
            ReplaceBuiltinSphere(inst);
            return inst;
        }

        static Mesh _customSphereMesh;
        static void ReplaceBuiltinSphere(GameObject root)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh != null && mf.sharedMesh.name == "Sphere")
                {
                    if (_customSphereMesh == null)
                        _customSphereMesh = ProceduralMeshes.CreateSphere(0.5f, 16, 12, "CustomCoreSphere");
                    mf.sharedMesh = _customSphereMesh;
                }
            }
        }

        public static void CreatePillarVisual(Transform parent, Vector3 localPos, Vector3 targetSize, int layer = 0)
        {
            var art = ArtCatalog.Load();
            if (art != null && art.wallPillarPrefab != null)
            {
                var holder = new GameObject("Pillar");
                holder.transform.SetParent(parent, false);
                holder.transform.localPosition = localPos;
                InstantiateFitted(art.wallPillarPrefab, holder.transform, targetSize, uniform: false, bottomAtZero: false);
                if (layer != 0) SetLayerRecursive(holder, layer);
                return;
            }

            var fb = new GameObject("Pillar");
            fb.transform.SetParent(parent, false);
            fb.transform.localPosition = localPos;
            fb.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateBox(targetSize, "PillarBox");
            fb.AddComponent<MeshRenderer>().sharedMaterial =
                MaterialLibrary.Lit("Steel", MaterialLibrary.Palette.Steel, 0.5f, 0.5f);
            if (layer != 0) fb.layer = layer;
        }

        public static void BuildEnvironment()
        {
            var floor = new GameObject("Floor");
            floor.transform.position = Vector3.zero;
            var col = floor.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, -0.05f, 0f);
            col.size = new Vector3(40f, 0.1f, 40f);

            var art = ArtCatalog.Load();
            if (art != null && art.roomBasePrefab != null && art.hexPillarsPrefab != null)
            {
                var env = new GameObject("Environment");
                var baseInst = Object.Instantiate(art.roomBasePrefab, env.transform);
                baseInst.name = "RoomBase";
                baseInst.transform.localPosition = new Vector3(1.64f, 1.55f, -15.66f);
                baseInst.transform.localRotation = new Quaternion(0f, 0.7071068f, 0.7071068f, 0f);

                var pillarsInst = Object.Instantiate(art.hexPillarsPrefab, env.transform);
                pillarsInst.name = "HexPillars";
                pillarsInst.transform.localPosition = new Vector3(-2.1263595f, -0.43f, -12.11f);
                pillarsInst.transform.localRotation = new Quaternion(-0.7071068f, 0f, 0f, 0.7071067f);

                env.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                env.transform.localScale = Vector3.one * 1.65f;
                Physics.SyncTransforms();

                Bounds pb = MeasureBounds(pillarsInst);
                env.transform.position += new Vector3(0f - pb.center.x, 0f - pb.max.y, -0.5f - pb.center.z);
                SetLayerRecursive(env, 2);
                return;
            }

            floor.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateFloor(15f, 2f);
            floor.AddComponent<MeshRenderer>().sharedMaterial =
                MaterialLibrary.Lit("Floor", MaterialLibrary.Palette.Floor, 0.1f, 0.25f);
        }

        public static RadiationEmitter CreateEmitter(Vector3 pos, Vector3 aimPos, EmissionMode mode,
            float rate, float speed, float coneAngle, float meanLife, ParticleCharge charge)
        {
            var art = ArtCatalog.Load();
            var go = new GameObject("Emitter");
            go.transform.position = pos;
            go.transform.LookAt(aimPos);

            var emitter = go.AddComponent<RadiationEmitter>();
            emitter.Mode = mode;
            emitter.ParticlesPerSecond = rate;
            emitter.ParticleSpeed = speed;
            emitter.ConeHalfAngleDeg = coneAngle;
            emitter.MeanLifetime = meanLife;
            emitter.Charge = charge;
            emitter.MuzzleOffset = 0.85f;

            var aim = new GameObject("AimTarget");
            aim.transform.position = aimPos;
            if (art != null && art.dosimeterPrefab != null)
            {
                var reticle = InstantiateFitted(art.dosimeterPrefab, aim.transform, Vector3.one * 0.34f, uniform: true, bottomAtZero: false);
                reticle.name = "AimReticle";
            }
            else
            {
                aim.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateSphere(0.16f, 10, 6, "AimReticle");
                var aimMr = aim.AddComponent<MeshRenderer>();
                aimMr.sharedMaterial = MaterialLibrary.Lit("AimReticle", MaterialLibrary.Palette.Hazard, 0.2f, 0.6f, MaterialLibrary.Palette.Hazard * 0.6f);
                aimMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            aim.AddComponent<AimHandle>();
            emitter.AimTarget = aim.transform;

            if (art != null && art.corePrefab != null)
            {
                var coreInst = InstantiateFitted(art.corePrefab, go.transform, Vector3.one * 1.35f, uniform: true, bottomAtZero: false);
                coreInst.name = "ReactorCore";
                SetLayerRecursive(coreInst, 2);
                var petals = coreInst.GetComponent<ReactorPetals>();
                if (petals == null) petals = coreInst.AddComponent<ReactorPetals>();
                var bridge = go.AddComponent<ReactorEmitterBridge>();
                bridge.Bind(emitter, petals);
            }
            else
            {
                var body = new GameObject("EmitterBody") { layer = 2 };
                body.transform.SetParent(go.transform, false);
                body.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateEmitterBody();
                body.AddComponent<MeshRenderer>().sharedMaterial =
                    MaterialLibrary.Lit("Emitter", MaterialLibrary.Palette.Emitter, 0.5f, 0.5f);
            }

            float standH = Mathf.Max(0.25f, pos.y - 0.55f);
            CreatePillarVisual(go.transform, new Vector3(0f, -pos.y + standH * 0.5f, 0f), new Vector3(0.38f, standH, 0.38f), layer: 2);

            SimulationEvents.PrimaryEmitter = emitter;
            return emitter;
        }

        public static RadiationDosimeter CreateDosimeter(string name, Vector3 pos, float radius,
            float threshold, bool showBar, bool inMonitor)
        {
            var art = ArtCatalog.Load();
            var go = new GameObject(name);
            go.transform.position = pos;

            if (art != null && art.dosimeterPrefab != null)
            {
                InstantiateFitted(art.dosimeterPrefab, go.transform, Vector3.one * (radius * 2f), uniform: true, bottomAtZero: false);
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateSphere(radius, 14, 9, "DosimeterSphere");
                go.AddComponent<MeshRenderer>().sharedMaterial =
                    MaterialLibrary.Lit("Dosimeter", new Color(0.25f, 0.9f, 0.35f), 0.1f, 0.8f, Color.black);
            }

            var sc = go.AddComponent<SphereCollider>();
            sc.radius = radius;
            sc.isTrigger = true;

            var d = go.AddComponent<RadiationDosimeter>();
            d.ShowIndicator = showBar;
            d.ShowInMonitor = inMonitor;
            d.SetThreshold(threshold);
            return d;
        }

        public static RadiationAbsorber CreateAbsorber(string name, Vector3 pos, float width, float height, float thickness)
        {
            var art = ArtCatalog.Load();
            var go = new GameObject(name);
            go.transform.position = pos;

            float sideX = Mathf.Max(0.1f, width * 0.5f - 0.12f);
            CreatePillarVisual(go.transform, new Vector3(-sideX, 0f, 0f), new Vector3(0.26f, height + 0.08f, thickness + 0.08f));
            CreatePillarVisual(go.transform, new Vector3(sideX, 0f, 0f), new Vector3(0.26f, height + 0.08f, thickness + 0.08f));

            var coreSlab = new GameObject("AttenuationCore");
            coreSlab.transform.SetParent(go.transform, false);
            coreSlab.AddComponent<MeshFilter>().sharedMesh =
                ProceduralMeshes.CreateBox(new Vector3(Mathf.Max(0.2f, width - 0.3f), height - 0.06f, thickness), "AbsorberCore");
            var mr = coreSlab.AddComponent<MeshRenderer>();
            Material fieldMat = art != null && art.energyFieldMaterial != null ? art.energyFieldMaterial
                              : art != null && art.absorberMaterial != null ? art.absorberMaterial
                              : MaterialLibrary.Lit("Concrete", MaterialLibrary.Palette.Concrete, 0.05f, 0.2f);
            mr.sharedMaterial = fieldMat;

            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(width, height, thickness);
            box.isTrigger = true;

            var abs = go.AddComponent<RadiationAbsorber>();
            abs.LinearAttenuationMu = 1.75f;
            abs.Density = 1f;
            return abs;
        }

        public static RadiationBlocker CreateBlocker(string name, Vector3 pos, float width, float height, float thickness)
        {
            var go = new GameObject(name);
            go.transform.position = pos;

            const int cols = 4;
            float colW = width / cols;
            for (int i = 0; i < cols; i++)
            {
                float x = -width * 0.5f + colW * (i + 0.5f);
                CreatePillarVisual(go.transform, new Vector3(x, 0f, 0f), new Vector3(colW * 1.04f, height, thickness));
            }

            go.AddComponent<BoxCollider>().size = new Vector3(width, height, thickness);
            return go.AddComponent<RadiationBlocker>();
        }

        public static RadiationReflector CreateMirror(string name, Vector3 pos, Quaternion rot)
        {
            var art = ArtCatalog.Load();
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.rotation = rot;

            if (art != null && art.mirrorPrefab != null)
            {
                InstantiateFitted(art.mirrorPrefab, go.transform, new Vector3(1.45f, 1.15f, 0.2f), uniform: true, bottomAtZero: false);
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateMirrorPlate(1.3f, 1.4f);
                go.AddComponent<MeshRenderer>().sharedMaterial =
                    MaterialLibrary.Lit("Mirror", MaterialLibrary.Palette.Mirror, 0.95f, 0.95f);
            }

            float standH = Mathf.Max(0.2f, pos.y - 0.55f);
            CreatePillarVisual(go.transform, new Vector3(0f, -pos.y + standH * 0.5f, 0f), new Vector3(0.22f, standH, 0.22f), layer: 2);

            go.AddComponent<BoxCollider>().size = new Vector3(1.45f, 1.15f, 0.08f);
            var refl = go.AddComponent<RadiationReflector>();
            refl.Reflectivity = 0.98f;
            return refl;
        }

        public static RadiationMagnet CreateMagnet(string name, Vector3 floorPos, float strength, Vector3 dir)
        {
            var art = ArtCatalog.Load();
            var go = new GameObject(name);
            go.transform.position = floorPos;

            if (art != null && art.magnetPrefab != null)
            {
                InstantiateFitted(art.magnetPrefab, go.transform, new Vector3(1.5f, 1.25f, 1.5f), uniform: true, bottomAtZero: true);
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateMagnetBody(1.2f, 1.6f, 1.6f);
                go.AddComponent<MeshRenderer>().sharedMaterial =
                    MaterialLibrary.Lit("MagnetRed", MaterialLibrary.Palette.MagnetRed, 0.55f, 0.5f);
            }

            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.2f, 0f);
            box.size = new Vector3(1.8f, 1.6f, 1.8f);
            box.isTrigger = true;

            var rm = go.AddComponent<RadiationMagnet>();
            rm.FieldStrength = strength;
            rm.FieldDirection = dir;
            rm.FieldEnabled = true;
            return rm;
        }

        public static RadiationModerator CreateModerator(string name, Vector3 centerPos, Vector3 size, float drag)
        {
            var go = new GameObject(name);
            go.transform.position = centerPos;

            CreatePillarVisual(go.transform, new Vector3(-size.x * 0.5f, 0f, 0f), new Vector3(0.22f, size.y, 0.22f), layer: 2);
            CreatePillarVisual(go.transform, new Vector3(size.x * 0.5f, 0f, 0f), new Vector3(0.22f, size.y, 0.22f), layer: 2);

            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            var mod = go.AddComponent<RadiationModerator>();
            mod.SetDrag(drag);
            return mod;
        }

        public static RadiationSecondarySource CreateSecondarySource(string name, Vector3 floorPos)
        {
            var art = ArtCatalog.Load();
            var go = new GameObject(name);
            go.transform.position = floorPos;

            if (art != null && art.secondaryCorePrefab != null)
            {
                var model = InstantiateFitted(art.secondaryCorePrefab, go.transform, Vector3.one * 1.2f, uniform: true, bottomAtZero: false);
                model.name = "SecondaryModel";
                model.transform.localPosition += new Vector3(0f, 1.2f, 0f);
                CreatePillarVisual(go.transform, new Vector3(0f, 0.32f, 0f), new Vector3(0.32f, 0.65f, 0.32f), layer: 2);
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateGraphiteRod(0.32f, 2.0f);
                go.AddComponent<MeshRenderer>().sharedMaterial =
                    MaterialLibrary.Lit("Graphite", MaterialLibrary.Palette.Graphite, 0.3f, 0.5f, Color.black);
            }

            var col = go.AddComponent<SphereCollider>();
            col.center = new Vector3(0f, 1.2f, 0f);
            col.radius = 0.62f;

            return go.AddComponent<RadiationSecondarySource>();
        }

        public static RadiationBlocker CreateClosedBoxWithWindow(string name, Vector3 center, Quaternion rot)
        {
            var art = ArtCatalog.Load();
            var go = new GameObject(name);
            go.transform.position = center;
            go.transform.rotation = rot;

            Material mat = art != null && art.wallPillarMaterial != null
                ? art.wallPillarMaterial
                : MaterialLibrary.Lit("Lead", MaterialLibrary.Palette.Lead, 0.6f, 0.4f);

            float w = 1.6f, h = 1.6f, d = 1.6f, t = 0.14f, win = 0.65f;

            void Wall(string partName, Vector3 localPos, Vector3 size)
            {
                var p = new GameObject(partName);
                p.transform.SetParent(go.transform, false);
                p.transform.localPosition = localPos;
                p.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshes.CreateBox(size, partName);
                p.AddComponent<MeshRenderer>().sharedMaterial = mat;
                p.AddComponent<BoxCollider>().size = size;
            }

            Wall("Floor", new Vector3(0f, -h * 0.5f, 0f), new Vector3(w, t, d));
            Wall("Ceiling", new Vector3(0f, h * 0.5f, 0f), new Vector3(w, t, d));
            Wall("Back", new Vector3(0f, 0f, d * 0.5f), new Vector3(w, h, t));
            Wall("Left", new Vector3(-w * 0.5f, 0f, 0f), new Vector3(t, h, d));
            Wall("Right", new Vector3(w * 0.5f, 0f, 0f), new Vector3(t, h, d));

            float sideW = (w - win) * 0.5f;
            float topH = (h - win) * 0.5f;
            Wall("FrontL", new Vector3(-(win + sideW) * 0.5f, 0f, -d * 0.5f), new Vector3(sideW, h, t));
            Wall("FrontR", new Vector3((win + sideW) * 0.5f, 0f, -d * 0.5f), new Vector3(sideW, h, t));
            Wall("FrontTop", new Vector3(0f, (win + topH) * 0.5f, -d * 0.5f), new Vector3(win, topH, t));
            Wall("FrontBot", new Vector3(0f, -(win + topH) * 0.5f, -d * 0.5f), new Vector3(win, topH, t));

            CreatePillarVisual(go.transform, new Vector3(-w * 0.5f, 0f, -d * 0.5f), new Vector3(0.22f, h + 0.1f, 0.22f), layer: 2);
            CreatePillarVisual(go.transform, new Vector3(w * 0.5f, 0f, -d * 0.5f), new Vector3(0.22f, h + 0.1f, 0.22f), layer: 2);
            CreatePillarVisual(go.transform, new Vector3(-w * 0.5f, 0f, d * 0.5f), new Vector3(0.22f, h + 0.1f, 0.22f), layer: 2);
            CreatePillarVisual(go.transform, new Vector3(w * 0.5f, 0f, d * 0.5f), new Vector3(0.22f, h + 0.1f, 0.22f), layer: 2);

            return go.AddComponent<RadiationBlocker>();
        }
    }
}

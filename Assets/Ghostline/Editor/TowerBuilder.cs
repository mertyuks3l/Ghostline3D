using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Ghostline.EditorTools
{
    /// Assembles the whole game from the Blender models and TowerData.
    /// Ghostline > Build everything is repeatable: edit TowerData, run it again.
    public static partial class TowerBuilder
    {
        const string Dir = "Assets/Ghostline/", Gen = Dir + "Generated/", ScenePath = Dir + "Scenes/MordaneTower.unity";
        const float Cell = 2, WallH = 4;
        const float DeckH = 0.6f, DeckW = 3.4f, RampL = 2.4f;      // the Platform model, see ArtSource/build_models.py

        static readonly Dictionary<string, Material> mats = new();
        static readonly Dictionary<string, GameObject> models = new(), prefabs = new();
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        [MenuItem("Ghostline/Build everything")]
        public static void BuildAll()
        {
            foreach (var d in new[] { "Materials", "Generated", "Prefabs", "Scenes", "Data", "Animation" }) Directory.CreateDirectory(Dir + d);
            AssetDatabase.Refresh();
            SetupLayers();
            SetupRendering();
            MakeMaterials();
            ImportModels();
            MakePrefabs();
            BuildScene();
        }

        [MenuItem("Ghostline/Build for Windows")]
        public static void BuildWindows() => BuildTo("Build/Windows/Ghostline.exe");

        /// Needs Unity's "Linux Build Support (Mono)" module.
        [MenuItem("Ghostline/Build for Linux")]
        public static void BuildLinux() => BuildTo("Build/Linux/Ghostline.x86_64");

        /// Windows last, so the editor is left set to Windows.
        [MenuItem("Ghostline/Build for Windows and Linux")]
        public static void BuildBoth() { BuildLinux(); BuildWindows(); }

        /// Needs Unity's "Android Build Support" module with its OpenJDK and SDK & NDK tools. Played with a keyboard and mouse.
        /// Signed with Unity's debug key, which is enough to install it by hand.
        [MenuItem("Ghostline/Build for Android")]
        public static void BuildAndroid() => BuildTo("Build/Android/Ghostline.apk");

        /// The same game plus the playtest bot: Ghostline.exe -ghostlineBot CarefulChair. Not for players.
        public static void BuildBot(string exe, bool profile = false) => BuildTo(exe, profile ? BuildOptions.Development : BuildOptions.None, "GHOSTLINE_BOT");

        /// From the command line: -executeMethod Ghostline.EditorTools.TowerBuilder.BuildTest -to C:/somewhere/Ghostline.exe
        public static void BuildTest() { var a = Environment.GetCommandLineArgs(); BuildBot(a[Array.IndexOf(a, "-to") + 1]); }

        static void BuildTo(string exe, BuildOptions options = BuildOptions.None, params string[] defines)
        {
            var target = exe.EndsWith(".apk") ? BuildTarget.Android : exe.EndsWith(".x86_64") ? BuildTarget.StandaloneLinux64 : BuildTarget.StandaloneWindows64;
            if (!BuildPipeline.IsBuildTargetSupported(BuildPipeline.GetBuildTargetGroup(target), target))
            {
                Debug.LogError($"[BUILD] Unity can not build for {target} yet. In Unity Hub, add its build support module to this editor and restart Unity.");
                return;
            }
            PlayerSettings.productName = "Ghostline Kill Switch";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Ghostline/Scenes/MordaneTower.unity" }, locationPathName = exe, extraScriptingDefines = defines,
                target = target, options = options
            });
            var s = report.summary;
            Debug.Log($"[BUILD] {exe} {s.result} errors={s.totalErrors} warnings={s.totalWarnings} size={s.totalSize / 1048576} MB in {s.totalTime.TotalSeconds:0}s");
        }

        /// Unity.exe -batchmode -projectPath ... -executeMethod Ghostline.EditorTools.TowerBuilder.Playtest -ghostlineBot CarefulChair
        public static void Playtest() { BuildAll(); EditorApplication.EnterPlaymode(); }

        // --------------------------------------------------------------- project

        static void SetupLayers()
        {
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var l = so.FindProperty("layers");
            void Set(int i, string n) => l.GetArrayElementAtIndex(i).stringValue = n;
            Set(Layers.Player, "Player"); Set(Layers.Enemy, "Enemy"); Set(Layers.Glass, "Glass"); Set(Layers.Door, "Door"); Set(Layers.Device, "Device"); Set(Layers.Prop, "Prop");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupRendering()
        {
            var so = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/Settings/PC_RPAsset.asset"));
            so.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 4096;
            so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8;
            so.FindProperty("m_ShadowDistance").floatValue = 45;
            so.ApplyModifiedPropertiesWithoutUndo();
            PlayerSettings.productName = "Ghostline Kill Switch";      // also a folder name on Windows, so no colon
            PlayerSettings.companyName = "Ghostline";
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h[0] == '#' ? h : "#" + h, out var c); return c; }

        static void MakeMaterials()
        {
            mats.Clear();
            // name, colour, metallic, smoothness, emission strength
            void M(string n, string hex, float metal, float smooth, float glow = 0, float alpha = 1)
            {
                string path = Dir + "Materials/" + n + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
                var c = Hex(hex); c.a = alpha;
                m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
                m.enableInstancing = true;
                if (glow > 0)
                {
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    m.SetColor("_EmissionColor", c.linear * glow);
                }
                if (alpha < 1)
                {
                    m.SetFloat("_Surface", 1); m.SetOverrideTag("RenderType", "Transparent");
                    // exactly what URP itself writes for transparent materials. Plain SrcAlpha here made builds crash while quitting (Direct3D 12)
                    m.SetFloat("_SrcBlend", (int)BlendMode.One); m.SetFloat("_SrcBlendAlpha", (int)BlendMode.One); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    m.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetFloat("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
                }
                EditorUtility.SetDirty(m);
                mats[n] = m;
            }
            M("Dark", "1a1d29", 0.3f, 0.55f); M("Panel", "3a4156", 0.35f, 0.5f); M("Metal", "66728c", 0.7f, 0.55f); M("Light", "a8b3c7", 0.2f, 0.5f);
            M("Wall", "474f68", 0.1f, 0.35f); M("Floor", "2b3042", 0.25f, 0.82f); M("Cloth", "22273a", 0, 0.2f); M("Jacket", "4a3478", 0.1f, 0.45f);
            M("Skin", "c58d6a", 0, 0.3f); M("Suit", "e6e0d4", 0, 0.3f); M("Gold", "d9a441", 0.85f, 0.7f); M("Hair", "191318", 0, 0.4f);
            M("Armor", "4a5269", 0.5f, 0.5f); M("Wood", "6b4536", 0, 0.45f); M("Plant", "2f8a62", 0, 0.3f); M("Fabric", "7d2b4d", 0, 0.2f);
            M("Hazard", "d9a521", 0.2f, 0.4f); M("Concrete", "14161f", 0.05f, 0.84f); M("Glass", "5fb9d6", 0.1f, 0.95f, 0, 0.13f);
            M("NCyan", "22e6ff", 0, 0.5f, 3.2f); M("NMagenta", "ff2a9d", 0, 0.5f, 3.2f); M("NAmber", "ffa52e", 0, 0.5f, 3f); M("NRed", "ff2b3d", 0, 0.5f, 3.6f);
            M("NWhite", "d9ecff", 0, 0.5f, 2.4f); M("NGreen", "43ff9a", 0, 0.5f, 2.6f); M("NScreen", "2a8cff", 0, 0.5f, 1.3f);
            M("LampOff", "20242f", 0, 0.5f);
            // the cast
            M("Chrome", "c3cddd", 0.85f, 0.78f); M("Leather", "2a2c38", 0.05f, 0.55f); M("JacketY", "f0b41a", 0, 0.45f); M("Suitskin", "12151f", 0.1f, 0.6f);
            M("Crimson", "a3182b", 0.25f, 0.55f); M("Olive", "555b41", 0, 0.25f); M("Shell", "d5dae2", 0.1f, 0.65f); M("SkinDark", "7f4e35", 0, 0.35f);
            M("SkinPale", "d3a98f", 0, 0.35f); M("HairPink", "ee2a88", 0, 0.45f); M("HairTip", "24c3e2", 0, 0.45f); M("HairWhite", "9aa0ae", 0, 0.4f);

            // Halo Arena: warm and worn backstage, plum, pearl and rose gold out front
            M("Plaster", "a39587", 0, 0.2f); M("Breeze", "94877a", 0, 0.15f); M("BreezeB", "7f7266", 0, 0.15f); M("Oxblood", "74242f", 0, 0.6f); M("Cream", "e0d0b0", 0, 0.3f);
            M("Screed", "7a7069", 0, 0.5f); M("Plank", "94623d", 0, 0.5f); M("PlankB", "7a4d2e", 0, 0.5f); M("Walnut", "4d2f22", 0, 0.55f); M("Velvet", "8a3560", 0, 0.12f);
            M("Plum", "432850", 0.05f, 0.4f); M("Soot", "241e26", 0.1f, 0.4f); M("Steel", "8f878c", 0.6f, 0.5f); M("Rosegold", "dc9680", 0.7f, 0.65f); M("Pearl", "ece4ee", 0, 0.45f);
            M("Teal", "2f8f8a", 0, 0.65f); M("Foam", "3b3048", 0, 0.05f); M("Carpet", "4b2a47", 0, 0.05f); M("Blossom", "ff8fc4", 0, 0.2f); M("Rust", "a3552f", 0.1f, 0.3f);
            M("ShirtA", "c2477a", 0, 0.25f); M("ShirtB", "3f7f9f", 0, 0.25f); M("ShirtC", "d9a441", 0, 0.25f); M("ShirtD", "7a5cc0", 0, 0.25f); M("Mirror", "93a3ba", 0.5f, 0.7f);
            M("NPink", "ff5fb0", 0, 0.5f, 3f); M("NWarm", "ffc98a", 0, 0.5f, 2.6f); M("NViolet", "9a5cff", 0, 0.5f, 3f);

            Material S(string n, string shader)
            {
                string path = Dir + "Materials/" + n + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!m) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
                return mats[n] = m;
            }
            S("Glow", "Ghostline/Glow"); S("NightSky", "Ghostline/NightSky"); S("LedWall", "Ghostline/LedWall"); S("Beam", "Ghostline/Beam");
        }

        static void ImportModels()
        {
            models.Clear();
            foreach (var file in Directory.GetFiles(Dir + "Models", "*.fbx"))
            {
                string path = file.Replace('\\', '/');
                var imp = (ModelImporter)AssetImporter.GetAtPath(path);
                imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                imp.animationType = ModelImporterAnimationType.None;
                imp.importAnimation = imp.importCameras = imp.importLights = false;
                imp.preserveHierarchy = true;
                imp.isReadable = true;
                imp.importNormals = ModelImporterNormals.Import;
                imp.bakeAxisConversion = false;
                foreach (var kv in mats) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                imp.SaveAndReimport();
                models[Path.GetFileNameWithoutExtension(path)] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
        }

        // --------------------------------------------------------------- helpers

        static GameObject New(string name, Transform parent, Vector3 pos = default, float yaw = 0)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return g;
        }

        static GameObject Model(string name, Transform parent, Vector3 pos = default, float yaw = 0)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(models[name], parent);
            g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return g;
        }

        static readonly Dictionary<string, string> joints = new()
        {
            ["Torso"] = "Hips", ["Head"] = "Torso", ["ArmL"] = "Torso", ["ArmR"] = "Torso", ["ForeL"] = "ArmL", ["ForeR"] = "ArmR", ["Gun"] = "ForeR",
            ["LegL"] = "Hips", ["LegR"] = "Hips", ["ShinL"] = "LegL", ["ShinR"] = "LegR", ["Turret"] = "Base", ["ThighL"] = "Base", ["ThighR"] = "Base", ["CalfL"] = "ThighL", ["CalfR"] = "ThighR", ["FootL"] = "CalfL", ["FootR"] = "CalfR",
            ["Rotor0"] = "Body", ["Rotor1"] = "Body", ["Rotor2"] = "Body", ["Rotor3"] = "Body",
            ["Mouth"] = "Head", ["Lip"] = "Head", ["Lids"] = "Head"
        };

        /// Characters share colour names with the building but get brighter copies that hold a little light
        /// of their own, so implants and faces stay readable in dark rooms.
        static Material CastMaterial(Material src)
        {
            if (!src || src.IsKeywordEnabled("_EMISSION")) return src;
            string key = "Cast " + src.name;
            if (mats.TryGetValue(key, out var m)) return m;
            string path = Dir + "Materials/" + key + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
            m.CopyPropertiesFromMaterial(src);
            Color c = src.GetColor("_BaseColor"); float lum = c.grayscale, up = Mathf.Lerp(1.75f, 1.1f, Mathf.InverseLerp(0.08f, 0.6f, lum));
            c = new Color(c.r * up, c.g * up, c.b * up, 1);
            m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", Mathf.Min(0.35f, src.GetFloat("_Metallic")));
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; m.SetColor("_EmissionColor", c.linear * 0.13f);
            EditorUtility.SetDirty(m);
            return mats[key] = m;
        }

        /// Models arrive as flat parts with correct pivots; nest them into a working skeleton.
        static GameObject Rigged(string model, Transform parent)
        {
            var g = Model(model, parent);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            var parts = g.GetComponentsInChildren<Transform>().Where(t => t.gameObject != g).ToDictionary(t => t.name);
            foreach (var kv in parts)
            {
                string up = model == "SecurityCamera" && kv.Key == "Head" ? "Mount" : joints.TryGetValue(kv.Key, out var j) ? j : null;
                if (up != null && parts.TryGetValue(up, out var t)) kv.Value.SetParent(t, true);
            }
            if (model != "SecurityCamera")
                foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(CastMaterial).ToArray();
            g.name = "Model";
            return g;
        }

        static Transform Find(GameObject g, string n) => g.GetComponentsInChildren<Transform>(true).First(t => t.name == n && t.gameObject != g);

        static void SetLayer(GameObject g, int layer) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }

        static Bounds ModelBounds(string name)
        {
            var b = new Bounds(); bool first = true;
            foreach (var f in models[name].GetComponentsInChildren<MeshFilter>())
            {
                var m = f.sharedMesh.bounds; var w = f.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var p = w.MultiplyPoint3x4(m.center + Vector3.Scale(m.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1)));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        static float F(string s) => float.Parse(s, Inv);

        // --------------------------------------------------------- static batching

        static readonly Dictionary<(Transform, Material, int), List<CombineInstance>> batch = new();
        static string meshAsset;

        static void Static(string model, Transform root, Vector3 pos, float yaw = 0, Vector3? scale = null)
        {
            var trs = Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), scale ?? Vector3.one);
            int chunk = Mathf.FloorToInt(pos.x / 14) + 100 * Mathf.FloorToInt(pos.z / 14);
            foreach (var r in models[model].GetComponentsInChildren<MeshRenderer>())
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var key = (root, Skinned(r.sharedMaterials[s]), chunk);
                    if (!batch.TryGetValue(key, out var list)) batch[key] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = s, transform = trs * r.localToWorldMatrix });
                }
            }
        }

        /// A plain box, merged with everything else of the same material.
        static void Block(string material, Transform root, Vector3 centre, Vector3 size)
        {
            var key = (root, mats[material], 999);
            if (!batch.TryGetValue(key, out var list)) batch[key] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx"), transform = Matrix4x4.TRS(centre, Quaternion.identity, size) });
        }

        /// The same box as an object of its own, for things that move.
        static void LooseBlock(string material, Transform parent, Vector3 centre, Vector3 size)
        {
            var g = New(material + " block", parent, centre); g.transform.localScale = size;
            g.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            g.AddComponent<MeshRenderer>().sharedMaterial = mats[material];
        }

        static void FlushStatics()
        {
            meshAsset = Gen + "TowerMeshes.asset";
            AssetDatabase.DeleteAsset(meshAsset);
            bool first = true;
            foreach (var kv in batch)
            {
                var m = new Mesh { name = kv.Key.Item2.name, indexFormat = IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                m.Optimize();
                if (first) { AssetDatabase.CreateAsset(m, meshAsset); first = false; } else AssetDatabase.AddObjectToAsset(m, meshAsset);
                var g = New("Static " + kv.Key.Item2.name, kv.Key.Item1);
                g.AddComponent<MeshFilter>().sharedMesh = m;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = kv.Key.Item2;
                r.shadowCastingMode = kv.Key.Item2.name == "Glass" || kv.Key.Item2.name[0] == 'N' ? ShadowCastingMode.Off : ShadowCastingMode.On;
                GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic);
            }
            batch.Clear();
            AssetDatabase.SaveAssets();
        }

        static void Solid(Transform parent, Vector3 center, Vector3 size, float yaw, int layer = 0)
        {
            var g = New("Solid", parent, center, yaw);
            g.layer = layer;
            g.AddComponent<BoxCollider>().size = size;
        }

        static ParticleSystem Sparks(Transform parent, Vector3 pos, int burst, Color c, bool loop = false)
        {
            var g = New("Sparks", parent, pos);
            var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.playOnAwake = false; m.loop = loop; m.duration = 1; m.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.7f); m.startSpeed = new ParticleSystem.MinMaxCurve(2, 7);
            m.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f); m.startColor = c; m.gravityModifier = 1.4f; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 300;
            var e = ps.emission; e.rateOverTime = 0;
            if (burst > 0) e.SetBursts(new[] { new ParticleSystem.Burst(0, (short)burst), new ParticleSystem.Burst(0.25f, (short)(burst / 2)), new ParticleSystem.Burst(0.55f, (short)(burst / 2)) });
            var s = ps.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.12f;
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mats["Glow"]; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.04f; r.lengthScale = 1.5f;
            return ps;
        }

        // --------------------------------------------------------------- prefabs

        static GameObject Save(GameObject g)
        {
            var p = PrefabUtility.SaveAsPrefabAsset(g, Dir + "Prefabs/" + g.name + ".prefab");
            Object.DestroyImmediate(g);
            return prefabs[p.name] = p;
        }

        static VisionCone Cone(Transform parent, Transform source)
        {
            var g = New("Vision", parent);
            g.AddComponent<MeshFilter>();
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mats["Glow"]; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            var c = g.AddComponent<VisionCone>(); c.source = source;
            return c;
        }

        static NavMeshAgent Agent(GameObject g, float radius, float accel, float turn)
        {
            var a = g.AddComponent<NavMeshAgent>();
            a.radius = radius; a.height = 1.8f; a.acceleration = accel; a.angularSpeed = turn; a.stoppingDistance = 0.1f; a.autoBraking = true;
            a.enabled = false;      // switched on by the character once the NavMesh is loaded
            return a;
        }

        static void Glimmer(Transform parent, Vector3 pos, Color c, float intensity, float range)
        {
            var l = New("Glow light", parent, pos).AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
        }

        /// The numbers of the game, as assets. Made once with sensible values and never overwritten:
        /// after that they belong to whoever tunes them in the Inspector.
        static T Data<T>(string name, Action<T> first = null) where T : ScriptableObject
        {
            string path = Dir + "Data/" + name + ".asset";
            var d = AssetDatabase.LoadAssetAtPath<T>(path);
            if (d) return d;
            d = ScriptableObject.CreateInstance<T>(); first?.Invoke(d);
            AssetDatabase.CreateAsset(d, path);
            return d;
        }

        static HumanRig Animate(GameObject g)
        {
            var a = g.AddComponent<Animator>();
            a.runtimeAnimatorController = people; a.applyRootMotion = false; a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var rig = g.AddComponent<HumanRig>(); rig.hand = Find(g, "ForeR");
            return rig;
        }

        static RuntimeAnimatorController people;

        static void MakePrefabs()
        {
            prefabs.Clear();
            people = AnimationBuilder.Build(Dir + "Animation/", models["Guard"]);
            var guardStats = Data<EnemyStats>("Guard stats");
            var mechStats = Data<EnemyStats>("Walker mech stats", s =>
            {
                s.viewDistance = 12; s.viewAngle = 70; s.patrolSpeed = 1.1f; s.alertSpeed = 1.6f; s.chaseSpeed = 2.5f; s.holdRange = 10;
                s.damage = 5; s.shotGap = 0.1f; s.burst = 7; s.burstPause = 1.3f; s.windup = 0.9f; s.downTime = 14;
            });
            var droneStats = Data<EnemyStats>("Drone stats", s =>
            {
                s.viewDistance = 8.5f; s.viewAngle = 62; s.patrolSpeed = 1.9f; s.alertSpeed = 3; s.chaseSpeed = 5.4f; s.holdRange = 5;
                s.damage = 6; s.shotGap = 0.5f; s.burst = 2; s.burstPause = 1.1f; s.windup = 0.6f; s.downTime = 16;
            });

            var g = new GameObject("Player"); Rigged("Player", g.transform);
            var cc = g.AddComponent<CharacterController>(); cc.height = 1.75f; cc.radius = 0.28f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.2f; cc.skinWidth = 0.03f; cc.slopeLimit = 40;
            var pl = g.AddComponent<Player>(); pl.data = Data<PlayerStats>("Player stats"); pl.rig = Animate(g);
            Glimmer(g.transform, new Vector3(0, 1.4f, 0.5f), Hex("#22e6ff"), 0.5f, 3);
            Glimmer(g.transform, new Vector3(0.3f, 2.0f, -1.1f), Hex("#a9b6ff"), 1.3f, 2.6f);     // rim light, keeps the player readable in the dark
            SetLayer(g, Layers.Player); Save(g);

            // One brain, five bodies: people with different amounts of person left in them, and one with none.
            CapsuleCollider cap; Enemy e;
            foreach (var (n, job) in new[] { ("Guard", "Corporate soldier"), ("Merc", "Chromed mercenary"), ("Borg", "Optic borg"), ("Android", "Combat android"), ("Enforcer", "Bodyguard") })
            {
                g = new GameObject(n); Rigged(n, g.transform);
                Agent(g, 0.35f, 10, 420);
                cap = g.AddComponent<CapsuleCollider>(); cap.height = 1.8f; cap.radius = 0.3f; cap.center = Vector3.up * 0.9f;
                e = g.AddComponent<Enemy>(); e.kind = Enemy.Kind.Guard; e.displayName = job; e.data = guardStats;
                Glimmer(g.transform, new Vector3(-0.5f, 1.9f, 1.1f), Hex("#c9d6ff"), 1.1f, 2.4f); e.rig = Animate(g);
                e.eye = New("Eye", g.transform, new Vector3(0, 1.62f, 0.1f)).transform; e.muzzle = New("Muzzle", g.transform, new Vector3(0.22f, 1.4f, 0.95f)).transform;
                e.cone = Cone(g.transform, g.transform);
                SetLayer(g, Layers.Enemy); Save(g);
            }

            g = new GameObject("Sentry"); Rigged("Sentry", g.transform);
            Agent(g, 0.5f, 5, 160);
            cap = g.AddComponent<CapsuleCollider>(); cap.height = 1.6f; cap.radius = 0.55f; cap.center = Vector3.up * 0.8f;
            e = g.AddComponent<Enemy>(); e.kind = Enemy.Kind.Sentry; e.machine = g.AddComponent<MachineRig>();
            e.data = mechStats;
            e.eye = New("Eye", g.transform, new Vector3(0, 1.44f, 0.4f)).transform;
            e.muzzle = New("Muzzle", Find(g, "Turret"), new Vector3(0.5f, 0.23f, 0.75f)).transform;
            e.cone = Cone(g.transform, g.transform);
            Glimmer(g.transform, new Vector3(0, 1.3f, 0.7f), Hex("#ff2b3d"), 0.3f, 3);
            SetLayer(g, Layers.Enemy); Save(g);

            g = new GameObject("Drone"); Rigged("Drone", g.transform);
            Agent(g, 0.35f, 6, 220);
            e = g.AddComponent<Enemy>(); e.kind = Enemy.Kind.Drone; e.machine = g.AddComponent<MachineRig>(); e.machine.drone = true;
            e.data = droneStats;
            var body = Find(g, "Body");
            e.eye = New("Eye", body, new Vector3(0, -0.05f, 0.3f)).transform; e.muzzle = New("Muzzle", body, new Vector3(0, -0.17f, 0.35f)).transform;
            e.cone = Cone(g.transform, g.transform);
            var spot = New("Searchlight", body, new Vector3(0, -0.1f, 0.2f)).AddComponent<Light>(); spot.transform.localRotation = Quaternion.Euler(42, 0, 0);
            spot.type = LightType.Spot; spot.spotAngle = 52; spot.innerSpotAngle = 20; spot.range = 9; spot.intensity = 24; spot.color = Hex("#ff6a5a");
            SetLayer(g, Layers.Enemy); Save(g);

            foreach (var (n, cast) in new[] { ("CEO", Barks.Cast.Mordane), ("Mirelle", Barks.Cast.Mirelle) })
            {
                g = new GameObject(n); Rigged(n, g.transform);
                Agent(g, 0.32f, 8, 300).avoidancePriority = 10;        // everyone else steps aside
                cap = g.AddComponent<CapsuleCollider>(); cap.height = 1.8f; cap.radius = 0.28f; cap.center = Vector3.up * 0.9f;
                var who = g.AddComponent<Target>(); who.rig = Animate(g); who.cast = cast;
                who.eye = New("Eye", g.transform, new Vector3(0, 1.62f, 0.1f)).transform;
                SetLayer(g, Layers.Enemy); Save(g);
            }

            g = new GameObject("SecurityCamera"); Rigged("SecurityCamera", g.transform);
            var sc = g.AddComponent<SecurityCam>(); sc.head = Find(g, "Head");
            sc.lens = New("Lens", sc.head, new Vector3(0, 0, 0.45f)).transform;
            sc.cone = Cone(g.transform, sc.head);
            SetLayer(g, Layers.Device); Save(g);

            g = new GameObject("Door"); var dm = Model("Door", g.transform);
            var door = g.AddComponent<Door>(); door.leafL = Find(g, "DoorL"); door.leafR = Find(g, "DoorR"); door.status = Find(g, "Status").GetComponent<Renderer>();
            door.matOpen = mats["NGreen"]; door.matLocked = mats["NRed"]; door.matJammed = mats["NMagenta"];
            foreach (var leaf in new[] { door.leafL, door.leafR })
            {
                var bc = leaf.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(0.78f, 2.5f, 0.12f); bc.center = new Vector3(0, 1.25f, 0); leaf.gameObject.layer = Layers.Door;
            }
            var ob = g.AddComponent<NavMeshObstacle>(); ob.size = new Vector3(1.6f, 2, 0.5f); ob.center = Vector3.up; ob.carving = true; ob.enabled = false; door.blocker = ob;
            foreach (int s in new[] { -1, 1 }) Solid(g.transform, new Vector3(s * 0.88f, 2, 0), new Vector3(0.24f, 4, 0.3f), 0);
            Solid(g.transform, new Vector3(0, 3.25f, 0), new Vector3(2, 1.5f, 0.3f), 0);
            Save(g);

            g = new GameObject("Terminal"); Model("Terminal", g.transform);
            var te = g.AddComponent<Terminal>(); te.screen = g.GetComponentInChildren<MeshRenderer>(); te.liveMat = mats["NGreen"]; te.doneMat = mats["Panel"];
            Solid(g.transform, new Vector3(0, 0.9f, 0), new Vector3(0.9f, 1.8f, 0.6f), 0);
            Glimmer(g.transform, new Vector3(0, 1.6f, 0.7f), Hex("#43ff9a"), 2.2f, 4);
            Save(g);

            foreach (var (n, title, radius) in new[] { ("Vending", "Vending machine", 16f), ("Speaker", "Speaker", 14f) })
            {
                g = new GameObject(n); Model(n, g.transform);
                var d = g.AddComponent<Distraction>(); d.title = title; d.radius = radius; d.sparks = Sparks(g.transform, new Vector3(0, 1.2f, 0.45f), 30, Hex("#ffc36a"));
                var b = ModelBounds(n); Solid(g.transform, b.center, b.size, 0);
                if (n == "Vending") Glimmer(g.transform, new Vector3(0, 1.4f, 0.9f), Hex("#ff2a9d"), 2.5f, 4.5f);
                Save(g);
            }

            g = new GameObject("Can"); Model("Can", g.transform);
            cap = g.AddComponent<CapsuleCollider>(); cap.radius = 0.045f; cap.height = 0.15f;
            var rb = g.AddComponent<Rigidbody>(); rb.mass = 0.3f; rb.angularDamping = 0.6f;
            rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;   // fast and small: must not pass through walls
            g.AddComponent<Throwable>();
            SetLayer(g, Layers.Prop); Save(g);

            g = new GameObject("FuseBox"); Model("FuseBox", g.transform); g.AddComponent<FuseBox>(); Save(g);

            g = new GameObject("Elevator"); Model("Elevator", g.transform); g.AddComponent<Elevator>();
            Solid(g.transform, new Vector3(0, 1.7f, -0.2f), new Vector3(2.8f, 3.4f, 0.5f), 0);
            Glimmer(g.transform, new Vector3(0, 2.6f, 1), Hex("#ffb02e"), 3, 6); Save(g);
        }

        // ----------------------------------------------------------------- floors

        static Vector3 P(float c, float z, float y = 0) => new(c * Cell, y, z * Cell);

        static FloorMap BuildFloor(int index, Transform world)
        {
            var spec = TowerData.Floors[index];
            Wear(spec.skin);
            var go = New(spec.title, world, Vector3.up * spec.height);
            var t = go.transform;
            var map = go.AddComponent<FloorMap>();
            map.title = spec.title;
            map.ambient = spec.ambient.Split(' ').Select(Hex).ToArray();
            map.rows = spec.rows.Replace("\r", "").Split('\n');
            int W = map.Width, D = map.Depth;
            if (map.rows.Any(r => r.Length != W)) throw new Exception(spec.title + ": rows differ in length");
            var solids = New("Solids", t).transform;
            var statics = New("Statics", t).transform;
            bool Ext(char ch) => ch != '.' && spec.exterior.Contains(ch);

            // rooms
            var rooms = new List<Room>();
            foreach (var r in spec.rooms)
            {
                var a = r.Split('|');
                var rm = New("Room " + a[1], t).AddComponent<Room>();
                rm.id = a[0][0]; rm.label = a[1]; rm.lampOff = mats["LampOff"];
                rm.dim = spec.dim.Contains(rm.id); rm.openAir = Ext(rm.id) || spec.noCeiling.Contains(rm.id);
                int c0 = 99, c1 = -1, z0 = 99, z1 = -1;
                for (int z = 0; z < D; z++) for (int c = 0; c < W; c++) if (map.At(c, z) == rm.id) { c0 = Mathf.Min(c0, c); c1 = Mathf.Max(c1, c); z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z); }
                var lights = new List<Light>(); var lamps = new List<Renderer>();
                if (!Ext(rm.id))
                {
                    int w = c1 - c0 + 1, d = z1 - z0 + 1, nx = Mathf.Max(1, Mathf.RoundToInt(w / 4.2f)), nz = Mathf.Max(1, Mathf.RoundToInt(d / 3.6f));
                    for (int i = 0; i < nx; i++)
                        for (int k = 0; k < nz; k++)
                        {
                            float lc = c0 + w * (i + 0.5f) / nx, lz = z0 + d * (k + 0.5f) / nz;
                            if (map.At((int)lc, (int)lz) != rm.id) continue;        // a room that is not a rectangle
                            var p = P(lc, lz, WallH);
                            if (!spec.noCeiling.Contains(rm.id)) 
                            {
                                var lamp = Model(StyleOf(spec, rm.id).lamp, rm.transform, p).GetComponentInChildren<Renderer>();
                                if (spec.style != null) lamp.shadowCastingMode = ShadowCastingMode.Off;      // these hang below their own light
                                lamps.Add(lamp);
                            }
                            var l = New("Lamp", rm.transform, p + Vector3.down * 0.25f).AddComponent<Light>();
                            l.transform.localRotation = Quaternion.Euler(90, 0, 0);
                            l.type = LightType.Spot; l.spotAngle = 142; l.innerSpotAngle = 60; l.range = 11; l.intensity = rm.dim ? 7 : spec.style != null ? 32 : 26; l.color = Hex(a[2]);
                            l.shadows = (i + k) % 2 == 0 ? LightShadows.Soft : LightShadows.None; l.shadowStrength = 0.85f;
                            lights.Add(l);
                        }
                }
                rm.lights = lights.ToArray(); rm.lamps = lamps.ToArray();
                rooms.Add(rm);
            }
            map.rooms = rooms.ToArray();

            // floor slab, tiles, ceiling
            Solid(solids, new Vector3(W, -0.25f, D), new Vector3(W * 2, 0.5f, D * 2), 0);
            for (int z = 0; z < D; z++)
                for (int c = 0; c < W; c++)
                {
                    char id = map.At(c, z); if (id == '.') continue;
                    Static(Ext(id) && spec.street ? "GroundTile" : StyleOf(spec, id).floor, statics, P(c + 0.5f, z + 0.5f));
                    if (Ext(id) || spec.noCeiling.Contains(id)) continue;
                    Static(StyleOf(spec, id).ceil, statics, P(c + 0.5f, z + 0.5f, WallH));
                }
            for (int z = 0; z < D; z++)          // merged ceiling colliders, one strip per run
                for (int c = 0; c < W;)
                {
                    bool roof = !Ext(map.At(c, z)) && !spec.noCeiling.Contains(map.At(c, z)); int e = c;
                    while (e < W && (!Ext(map.At(e, z)) && !spec.noCeiling.Contains(map.At(e, z))) == roof) e++;
                    if (roof) Solid(solids, P((c + e) / 2f, z + 0.5f, WallH + 0.1f), new Vector3((e - c) * 2, 0.2f, 2), 0);
                    c = e;
                }

            // openings
            var open = new Dictionary<(int, int, bool), string[]>();
            var ops = new List<FloorMap.Opening>();
            foreach (var s in spec.doors)
            {
                var a = s.Split(' '); bool north = a[3] == "N"; int c = int.Parse(a[1]), z = int.Parse(a[2]);
                char from = map.At(c, z), to = north ? map.At(c, z + 1) : map.At(c + 1, z);
                if (from == to) throw new Exception($"{spec.title}: opening '{s}' is inside room {from}");
                open[(c, z, north)] = a;
                ops.Add(new FloorMap.Opening { c = c, z = z, north = north, type = a[0] == "vent" ? FloorMap.Edge.Vent : a[0] == "laser" ? FloorMap.Edge.Laser : a[0] == "open" ? FloorMap.Edge.Open : FloorMap.Edge.Door });
            }
            map.openings = ops.ToArray();

            // walls, along every edge where the room letter changes
            var corners = new Dictionary<(int, int), int>();
            void Corner(int c, int z, int bit) { corners.TryGetValue((c, z), out int v); corners[(c, z)] = v | bit; }
            void EdgeAt(int c, int z, bool north, char a, char b)
            {
                if (a == b) return;
                Vector3 pos = north ? P(c + 0.5f, z + 1) : P(c + 1, z + 0.5f); float yaw = north ? 0 : 90;
                char inside = Ext(a) || a == '.' ? b : a, outside = inside == a ? b : a;
                bool outer = outside == '.' || Ext(outside);
                if (a == '.' && Ext(b) || b == '.' && Ext(a))
                {
                    Solid(solids, pos + Vector3.up * 3, new Vector3(2, 6, 0.2f), yaw, Layers.Glass);
                    if (!spec.street) Static("Railing", statics, pos, yaw);
                    return;
                }
                if (north) { Corner(c, z + 1, 1); Corner(c + 1, z + 1, 2); } else { Corner(c + 1, z, 4); Corner(c + 1, z + 1, 8); }
                if (open.TryGetValue((c, z, north), out var op))
                {
                    if (op[0] is "door" or "vault")
                    {
                        var d = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["Door"], t);
                        d.transform.localPosition = pos; d.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                        Reskin(d);
                        var dc = d.GetComponent<Door>(); dc.clearance = op.Length > 4 ? int.Parse(op[4]) : 0; dc.hackable = op[0] == "door";
                        if (op.Length > 5) foreach (int s in new[] { 0, 180 })
                            Static("Sign_" + op[5], statics, pos + Quaternion.Euler(0, yaw + s, 0) * new Vector3(0, 0, 0.24f) + Vector3.up * 3.2f, yaw + s);
                    }
                    else if (op[0] == "vent")
                    {
                        Static("WallVent", statics, pos, yaw);
                        var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                        foreach (int s in new[] { -1, 1 }) Solid(solids, pos + side * (s * 0.8f) + Vector3.up * 2, new Vector3(0.4f, 4, 0.2f), yaw);
                        Solid(solids, pos + Vector3.up * 2.6f, new Vector3(2, 2.8f, 0.2f), yaw);
                    }
                    else
                    {
                        if (!spec.noCeiling.Contains(a) || !spec.noCeiling.Contains(b)) Static("CeilTile", statics, pos + Vector3.up * 3.9f, yaw, new Vector3(1, 1.5f, 0.15f));
                        if (op[0] == "laser") Laser(t, pos, yaw);
                        if (op.Length > 5) foreach (int s in new[] { 0, 180 })
                            Static("Sign_" + op[5], statics, pos + Quaternion.Euler(0, yaw + s, 0) * new Vector3(0, 0, 0.1f) + Vector3.up * 3.4f, yaw + s);
                    }
                    return;
                }
                bool win = outer && spec.windows.Contains(inside);
                if (win || spec.style == null) Static(win ? "WallWindow" : "Wall", statics, pos, yaw);
                else
                {
                    Static("WallCore", statics, pos, yaw);       // and on each side the panels of the room there
                    if (a != '.') Static(StyleOf(spec, a).side, statics, pos, yaw + 180);
                    if (b != '.') Static(StyleOf(spec, b).side, statics, pos, yaw);
                }
                if (win)
                {
                    Solid(solids, pos + Vector3.up * 0.2f, new Vector3(2, 0.45f, 0.2f), yaw);
                    Solid(solids, pos + Vector3.up * 2.2f, new Vector3(2, 3.6f, 0.16f), yaw, Layers.Glass);
                }
                else Solid(solids, pos + Vector3.up * 2, new Vector3(2, 4, 0.2f), yaw);
            }
            for (int z = -1; z < D; z++)
                for (int c = -1; c < W; c++)
                {
                    if (c >= 0) EdgeAt(c, z, true, map.At(c, z), map.At(c, z + 1));
                    if (z >= 0) EdgeAt(c, z, false, map.At(c, z), map.At(c + 1, z));
                }
            foreach (var kv in corners) if (kv.Value != 3 && kv.Value != 12) Static("Post", statics, P(kv.Key.Item1, kv.Key.Item2));

            // props
            foreach (var s in spec.props)
            {
                var a = s.Split(' '); var pos = P(F(a[1]), F(a[2])); float yaw = F(a[3]);
                Static(a[0], statics, pos, yaw);
                var b = ModelBounds(a[0]);
                var size = b.size; var center = b.center;
                if (a[0] == "Bar")     // counter and shelf, with walking space between them
                {
                    Solid(solids, pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0.6f, 0), new Vector3(4.2f, 1.2f, 0.9f), yaw);
                    Solid(solids, pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 1.2f, -1.35f), new Vector3(4, 2.4f, 0.4f), yaw);
                    continue;
                }
                if (a[0] is "Vanity" or "Buffet")     // a table you can put things on, and what stands at the back of it
                {
                    float top = a[0] == "Buffet" ? 0.93f : 0.77f;
                    if (a[0] == "Vanity") Solid(solids, pos + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 1.4f, -0.34f), new Vector3(1.5f, 1.25f, 0.1f), yaw);
                    center.y = top / 2; size.y = top;
                }
                if (a[0] == "Plant") size = new Vector3(0.6f, 1.2f, 0.6f);
                if (a[0] == "StreetLamp") { size = new Vector3(0.3f, 4.8f, 0.3f); center = Vector3.up * 2.4f; }
                if (a[0] is "Planter") size.z = 0.6f;
                Solid(solids, pos + Quaternion.Euler(0, yaw, 0) * center, size, yaw);
            }
            foreach (var s in spec.blocks)
            {
                var a = s.Split(' '); var size = new Vector3(F(a[3]), F(a[5]), F(a[4]));
                var pos = P(F(a[1]), F(a[2]), (a.Length > 6 ? F(a[6]) : 0) + size.y / 2);
                if (a[0] is not ("None" or "Crowd")) Block(a[0], statics, pos, size);      // only there to bump into: something else shows what it is
                if (a[^1] != "air") Solid(solids, pos, size, 0, a[0] == "Glass" ? Layers.Glass : 0);
            }
            // walk-over platforms: a deck with a ramp at each end, sized like the Blender model
            foreach (var s in spec.platforms)
            {
                var a = s.Split(' '); var pos = P(F(a[0]), F(a[1])); float yaw = F(a[2]);
                Static("Platform", statics, pos, yaw);
                var turn = Quaternion.Euler(0, yaw, 0);
                Solid(solids, pos + Vector3.up * (DeckH / 2), new Vector3(DeckW, DeckH, RampL), yaw);
                float slope = Mathf.Atan2(DeckH, RampL), along = Mathf.Sqrt(RampL * RampL + DeckH * DeckH);
                foreach (int side in new[] { -1, 1 })
                {
                    // a thin tilted box whose top face runs from the floor to the edge of the deck
                    var tilt = turn * Quaternion.Euler(side * slope * Mathf.Rad2Deg, 0, 0);
                    var r = New("Ramp", solids, pos + turn * new Vector3(0, DeckH / 2, side * RampL) - tilt * Vector3.up * 0.1f);
                    r.transform.localRotation = tilt;
                    r.AddComponent<BoxCollider>().size = new Vector3(DeckW, 0.2f, along);
                }
            }
            foreach (var s in spec.colliderless) { var a = s.Split(' '); Static(a[0], statics, P(F(a[1]), F(a[2]), F(a[4])), F(a[3])); }

            GameObject Put(string prefab, float c, float z, float yaw, float y = 0)
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[prefab], t);
                g.transform.localPosition = P(c, z, y); g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                if (prefab is "SecurityCamera" or "Vending" or "Speaker" or "FuseBox") Reskin(g);
                return g;
            }

            foreach (var s in spec.cams) { var a = s.Split(' '); Put("SecurityCamera", F(a[0]), F(a[1]), F(a[2]), 3.25f).GetComponent<SecurityCam>().sweep = F(a[3]); }
            foreach (var s in spec.noise) { var a = s.Split(' '); Put(a[0], F(a[1]), F(a[2]), F(a[3])); }
            Physics.SyncTransforms();
            foreach (var s in spec.cans)       // stands on whatever is there: the floor, a desk, a crate
            {
                var a = s.Split(' '); var at = t.position + P(F(a[0]), F(a[1]), 2.6f);
                float top = Physics.Raycast(at, Vector3.down, out var hit, 3, 1) ? hit.point.y - t.position.y : 0;
                Put("Can", F(a[0]), F(a[1]), 0, top + 0.08f);
            }
            foreach (var s in spec.fuses)
            {
                var a = s.Split(' ');
                Put("FuseBox", F(a[0]), F(a[1]), F(a[2])).GetComponent<FuseBox>().rooms = rooms.Where(r => a[3].Contains(r.id)).ToArray();
            }
            foreach (var s in spec.enemies)
            {
                var a = s.Split('|'); string kind = a[0].Trim();
                var stops = a.Skip(1).Select(x =>
                {
                    var n = x.Trim().Split(' ').Select(F).ToArray();
                    return new Enemy.Stop { pos = t.position + P(n[0], n[1]), yaw = n[2], wait = n[3] };
                }).ToArray();
                var g = Put(kind == "Escort" ? "Enforcer" : kind, 0, 0, stops[0].yaw);
                g.transform.position = stops[0].pos;
                g.GetComponent<Enemy>().route = stops;
                if (kind == "Escort") g.name = "Bodyguard";
            }
            Wear(null);
            return map;
        }

        static void Laser(Transform floor, Vector3 pos, float yaw)
        {
            var g = New("Laser gate", floor, pos, yaw);
            foreach (int s in new[] { -1, 1 }) Model("LaserEmitter", g.transform, new Vector3(s * 0.9f, 0, 0), s * 90);
            var beams = New("Beams", g.transform).transform;
            foreach (float y in new[] { 0.35f, 0.8f, 1.25f, 1.7f }) { var b = Model("LaserBeam", beams, Vector3.up * y); b.transform.localScale = new Vector3(1.8f, 1, 1); }
            Glimmer(beams, Vector3.up, Hex("#ff2b3d"), 2.5f, 4);
            var bc = g.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(2, 2.4f, 0.35f); bc.center = Vector3.up * 1.2f;
            g.AddComponent<LaserGate>().beams = beams.gameObject;
        }

        // ------------------------------------------------------------------ scene

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            batch.Clear();
            var world = new GameObject("Tower").transform;

            var gmGo = new GameObject("Game");
            var gm = gmGo.AddComponent<GameManager>();
            gmGo.AddComponent<Alarm>().data = Data<AlarmRules>("Alarm rules"); gmGo.AddComponent<HackSystem>(); gmGo.AddComponent<Sfx>(); gmGo.AddComponent<Concert>();
            var fx = gmGo.AddComponent<Fx>(); fx.glow = mats["Glow"]; fx.sparks = Sparks(gmGo.transform, default, 0, Hex("#9fe8ff"));

            int floors = TowerData.Floors.Length;
            gm.floors = new FloorMap[floors]; gm.spawns = new Transform[floors]; gm.targets = new Target[Missions.All.Length];
            for (int i = 0; i < floors; i++)
            {
                gm.floors[i] = BuildFloor(i, world);
                var s = TowerData.Floors[i].spawn;
                gm.spawns[i] = New("Spawn " + (i + 1), world, P(s.x, s.y, TowerData.Floors[i].height + 0.05f), s.z).transform;
            }
            gm.difficulties = new[]
            {
                Data<Difficulty>("Difficulty easy", d => { d.label = "Easy"; d.summary = "More health, slower guards, short searches"; d.health = 100 / 60f; d.notice = 0.7f; d.search = 10 / 15f; }),
                Data<Difficulty>("Difficulty normal", d => { d.label = "Normal"; d.summary = "The way it is meant to be played"; }),
                Data<Difficulty>("Difficulty hard", d => { d.label = "Hard"; d.summary = "Less health, sharper guards, long searches"; d.health = 40 / 60f; d.notice = 1.35f; d.search = 22 / 15f; }),
            };
            MordaneSpecials(gm); EncoreSpecials(gm); DressBackstage(gm.floors[3]); DressArena(gm);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefabs["Player"]);
            player.transform.position = gm.spawns[0].position;
            gm.player = player.GetComponent<Player>();

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); cam.nearClipPlane = 0.06f; cam.farClipPlane = 420; cam.fieldOfView = 60;
            camGo.AddComponent<AudioListener>();
            var cd = camGo.AddComponent<UniversalAdditionalCameraData>(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            gm.cam = Cameras(camGo);
            gm.titleView = New("Title view", world, new Vector3(5.5f, 1.5f, -0.6f)).transform;
            gm.titleView.localRotation = Quaternion.Euler(-17, 38, 0);

            City(world, gm);
            Atmosphere(world);
            Interface();
            FlushStatics();

            var nav = new GameObject("Navigation").AddComponent<NavMeshSurface>();
            nav.collectObjects = CollectObjects.All;
            nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            nav.layerMask = (1 << 0) | (1 << Layers.Glass);
            nav.overrideVoxelSize = true; nav.voxelSize = 0.1f;
            nav.buildHeightMesh = true;      // feet follow the ramps exactly instead of the simplified NavMesh
            Physics.SyncTransforms();
            nav.BuildNavMesh();
            AssetDatabase.DeleteAsset(Gen + "NavMesh.asset");
            AssetDatabase.CreateAsset(nav.navMeshData, Gen + "NavMesh.asset");

            for (int i = 1; i < floors; i++) gm.floors[i].gameObject.SetActive(false);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("[Ghostline] Tower built");
        }

        /// One real camera, and three Cinemachine cameras that take turns telling it where to be.
        static PlayerCamera Cameras(GameObject real)
        {
            var brain = real.AddComponent<CinemachineBrain>();
            brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
            var pc = real.AddComponent<PlayerCamera>();
            var root = new GameObject("Cameras").transform;
            pc.pivot = New("Camera pivot", root).transform;

            CinemachineCamera Cm(string name, float fov)
            {
                var c = New(name, root).AddComponent<CinemachineCamera>();
                c.Lens.FieldOfView = fov; c.Lens.NearClipPlane = 0.06f; c.Lens.FarClipPlane = 420;
                return c;
            }
            pc.titleCam = Cm("Title camera", 58);
            pc.lensCam = Cm("Security camera view", 72);
            pc.shoulderCam = Cm("Shoulder camera", 60);
            pc.shoulderCam.Follow = pc.pivot;
            pc.follow = pc.shoulderCam.gameObject.AddComponent<CinemachineThirdPersonFollow>();
            pc.follow.Damping = Vector3.zero; pc.follow.VerticalArmLength = 0; pc.follow.CameraSide = 1;
            pc.follow.ShoulderOffset = new Vector3(pc.shoulder, 0, 0); pc.follow.CameraDistance = pc.distance;
            pc.follow.AvoidObstacles = new CinemachineThirdPersonFollow.ObstacleSettings
            {
                Enabled = true, CollisionFilter = Layers.CameraBlock, IgnoreTag = "", CameraRadius = 0.2f, DampingIntoCollision = 0, DampingFromCollision = 0.4f
            };
            var ears = pc.shoulderCam.gameObject.AddComponent<CinemachineImpulseListener>();       // feels the shakes
            ears.ChannelMask = 1; ears.Gain = 1; ears.Use2DDistance = false; ears.UseCameraSpace = true;
            pc.impulse = real.AddComponent<CinemachineImpulseSource>();
            pc.impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            pc.impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Rumble;
            pc.impulse.ImpulseDefinition.ImpulseDuration = 0.3f;
            return pc;
        }

        static GameObject PutOn(FloorMap floor, string prefab, float c, float z, float yaw)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[prefab], floor.transform);
            g.transform.localPosition = P(c, z); g.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return g;
        }
        static void Term(FloorMap floor, float c, float z, float yaw, Terminal.Effect e, string label, int rings)
        {
            var t = PutOn(floor, "Terminal", c, z, yaw).GetComponent<Terminal>();
            t.effect = e; t.label = label; t.difficulty = rings;
        }
        /// A lift to another floor, or with -1 the doors the player just came out of.
        static void Lift(FloorMap floor, float c, float z, float yaw, int clearance, int to)
        {
            var g = PutOn(floor, "Elevator", c, z, yaw); var l = g.GetComponent<Elevator>();
            if (to < 0) Object.DestroyImmediate(l); else { l.clearance = clearance; l.toFloor = to; }
        }
        static KillDevice Accident(GameObject g, string cue, string label, string action, string death, ParticleSystem sparks, Transform drop = null)
        {
            var k = g.AddComponent<KillDevice>();
            k.cue = cue; k.label = label; k.action = action; k.death = death; k.sparks = sparks; k.drop = drop;
            return k;
        }
        static void WayOut(Transform floor, float c, float z)
        {
            var pad = New("Extraction", floor, P(c, z));
            Model("LandingPad", pad.transform).transform.localScale = new Vector3(0.88f, 1, 0.88f);
            Model("VTOL", pad.transform, new Vector3(0, 0.12f, 0), 250);
            Solid(pad.transform, new Vector3(0, 1.1f, 0), new Vector3(1.9f, 2.2f, 5.2f), 250);
            pad.AddComponent<Extraction>();
            Glimmer(pad.transform, new Vector3(0, 2.6f, 2.6f), Hex("#43ff9a"), 6, 9); Glimmer(pad.transform, new Vector3(-3, 1, -2), Hex("#22e6ff"), 6, 8);
        }
        static void GiveBodyguard(Transform floor, Target who) { foreach (var e in floor.GetComponentsInChildren<Enemy>()) if (e.name == "Bodyguard") e.escort = who; }

        /// The one-of-a-kind objects of the first mission: terminals, lifts, Mordane, his accidents, the way out.
        static void MordaneSpecials(GameManager gm)
        {
            Term(gm.floors[0], 9.5f, 15.6f, 180, Terminal.Effect.Clearance1, "the security mainframe", 2);
            Term(gm.floors[1], 12.6f, 0.45f, 0, Terminal.Effect.Lasers, "the laser grid", 2);
            Term(gm.floors[1], 21, 15.6f, 180, Terminal.Effect.Clearance2, "the server core", 3);
            Term(gm.floors[2], 16.6f, 0.45f, 0, Terminal.Effect.Interlocks, "the safety interlocks", 3);
            Lift(gm.floors[0], 15.5f, 15.75f, 180, 1, 1);
            Lift(gm.floors[1], 2.5f, 15.75f, 180, 0, -1);
            Lift(gm.floors[1], 23.5f, 0.25f, 0, 2, 2);
            Lift(gm.floors[2], 2.5f, 0.25f, 0, 0, -1);

            var top = gm.floors[2].transform;
            Vector3 At(float c, float z) => top.position + P(c, z);

            // Monument hangs on a winch in the skylit hall
            var mon = New("Monument", top, P(13, 8.9f));
            var drop = New("Drop", mon.transform, Vector3.up * 2.45f).transform; Model("Statue", drop);
            Model("Winch", mon.transform, Vector3.up * 6.0f);
            foreach (int s in new[] { -1, 1 }) Model("Post", mon.transform, new Vector3(0, 6.15f, s * 6)).transform.localRotation = Quaternion.Euler(s * -90, 0, 0);
            foreach (float x in new[] { -0.35f, 0.35f }) { var cab = Model("LaserEmitter", drop, new Vector3(x, 2.6f, 0)); cab.transform.localScale = new Vector3(0.18f, 0.45f, 0.14f); }
            Accident(mon, "monument", "Monument winch", "Release magnet", "Crushed by his own monument", Sparks(mon.transform, Vector3.up * 0.4f, 120, Hex("#ffc36a")), drop).anchorHeight = 1.2f;
            Glimmer(mon.transform, new Vector3(0, 2.1f, 0), Hex("#ffd08a"), 9, 8);

            // Immersion chair
            var ch = New("Immersion chair", top, P(22, 9.4f), 180);
            Model("NeuroChair", ch.transform);
            Solid(ch.transform, new Vector3(0, 0.6f, -0.35f), new Vector3(1, 1.2f, 1.1f), 0);
            Accident(ch, "chair", "Immersion chair", "Overvolt", "Faulty immersion chair", Sparks(ch.transform, Vector3.up * 1.4f, 140, Hex("#ff7ad0"))).reach = 0.6f;
            Glimmer(ch.transform, new Vector3(0, 2, 0.6f), Hex("#ff2a9d"), 6, 7);

            // Silas Mordane
            var him = PutOn(gm.floors[2], "CEO", 3.6f, 10.2f, 180).GetComponent<Target>();
            him.panicRoom = At(23.5f, 1.8f);
            him.stops = new[]
            {
                new Target.Stop { label = "Working at his desk", bark = "desk", pos = At(3.6f, 9.85f), yaw = 180, time = 18, pose = HumanRig.Pose.Type, escort = At(5.8f, 8.4f), escortYaw = 180 },
                new Target.Stop { label = "Admiring his monument", bark = "monument", pos = At(13, 8.75f), yaw = 0, time = 16, pose = HumanRig.Pose.Admire, escort = At(11.2f, 7.3f), escortYaw = 200 },
                new Target.Stop { label = "In the immersion chair", bark = "chair", pos = At(22, 8.3f), yaw = 180, time = 24, pose = HumanRig.Pose.Sit, seated = true, seat = At(22, 9.36f), escort = At(16.9f, 9.4f), escortYaw = 270 },
                new Target.Stop { label = "Drinking at the bar", bark = "bar", pos = At(8.0f, 1.62f), yaw = 180, time = 14, pose = HumanRig.Pose.Normal, escort = At(10.6f, 2.6f), escortYaw = 0 },
            };
            gm.targets[0] = him;
            GiveBodyguard(top, him);
            WayOut(top, 21.8f, 14);
        }

        /// The same for the second mission: Mirelle, her lights and her hologram machine.
        static void EncoreSpecials(GameManager gm)
        {
            FloorMap below = gm.floors[3], arena = gm.floors[4]; var top = arena.transform;
            Vector3 At(float c, float z, float y = 0) => top.position + P(c, z, y);
            const float Stage = 0.6f;       // how high the stage is, see the blocks in TowerData

            Term(below, 9.5f, 15.6f, 180, Terminal.Effect.Clearance1, "the pass printer", 2);
            Term(arena, 10.5f, 0.45f, 0, Terminal.Effect.Booth, "the show controls", 3);
            Lift(below, 15.5f, 15.75f, 180, 1, 4);
            Lift(arena, 2.5f, 0.25f, 0, 0, -1);

            // The lighting rig hangs over the spot where she sings
            var rig = New("Lighting rig", top, P(13, 10.05f, Stage));
            var drop = New("Drop", rig.transform, Vector3.up * 4.6f).transform;
            for (int i = 0; i < 3; i++) Model("TrussBeam", drop, new Vector3(i * 2 - 2, 0.6f, 0));
            for (int i = 0; i < 5; i++)
            {
                LooseBlock("Soot", drop, new Vector3(i * 1.15f - 2.3f, 0.2f, 0), new Vector3(0.42f, 0.4f, 0.42f));
                LooseBlock(i % 2 == 0 ? "NPink" : "NWarm", drop, new Vector3(i * 1.15f - 2.3f, -0.01f, 0), new Vector3(0.34f, 0.03f, 0.34f));
            }
            foreach (float x in new[] { -1.6f, 1.6f }) LooseBlock("Soot", drop, new Vector3(x, 1.75f, 0), new Vector3(0.04f, 2.1f, 0.04f));
            var lights = Accident(rig, "encore_lights", "Lighting rig", "Release magnet", "Crushed by her own lights", Sparks(rig.transform, Vector3.up * 0.4f, 160, Hex("#ff7ad0")), drop);
            lights.reach = 2.2f; lights.anchorHeight = 0.2f;
            foreach (var (x, c) in new[] { (-5f, "#9a5cff"), (0f, "#ffe0cf"), (5f, "#ff4fa5") }) Glimmer(rig.transform, new Vector3(x, 4.2f, -1.2f), Hex(c), 5, 8);

            // The hologram machine: a lit plate between two emitters
            var holo = New("Hologram machine", top, P(11.2f, 14));
            LooseBlock("Soot", holo.transform, Vector3.up * 0.02f, new Vector3(2.2f, 0.04f, 1.6f));
            LooseBlock("NCyan", holo.transform, Vector3.up * 0.045f, new Vector3(1.3f, 0.01f, 1.2f));
            foreach (int s in new[] { -1, 1 }) Model("LaserEmitter", holo.transform, new Vector3(s * 0.95f, 0, 0), s * 90);
            Accident(holo, "encore_holo", "Hologram machine", "Overload", "Fried by her own hologram", Sparks(holo.transform, Vector3.up * 1.2f, 160, Hex("#7af0ff"))).reach = 0.9f;
            Glimmer(holo.transform, new Vector3(0, 2.2f, 0), Hex("#22e6ff"), 9, 7);

            var her = PutOn(arena, "Mirelle", 13, 9.9f, 180).GetComponent<Target>();
            her.transform.localPosition = P(13, 9.9f, Stage);
            her.panicRoom = At(1.4f, 14.4f);
            her.stops = new[]
            {
                new Target.Stop { label = "Singing on the main stage", bark = "sing", chatter = 9, pos = At(13, 9.9f, Stage), yaw = 180, time = 26, pose = HumanRig.Pose.Normal, escort = At(16.2f, 10.4f, Stage), escortYaw = 200 },
                new Target.Stop { label = "Standing in her hologram machine", bark = "holo", chatter = 8, pos = At(11.2f, 14), yaw = 180, time = 18, pose = HumanRig.Pose.Normal, escort = At(13.8f, 14.4f), escortYaw = 250 },
                new Target.Stop { label = "Getting ready in her suite", bark = "suite", chatter = 7, pos = At(2.4f, 14.75f), yaw = 0, time = 16, pose = HumanRig.Pose.Normal, escort = At(5.4f, 13.2f), escortYaw = 180 },
            };
            gm.targets[1] = her;
            GiveBodyguard(top, her);
            WayOut(top, 20.6f, 14);

            foreach (var (x, z, c) in new[] { (4f, 6.5f, "#7a5cff"), (9f, 8.6f, "#ff4fa5"), (17f, 8.6f, "#ff9a6a"), (22f, 6.5f, "#ff4fa5") }) Glimmer(top, P(x, z, 3.4f), Hex(c), 9, 10);
        }

        static void City(Transform world, GameManager gm)
        {
            var root = New("City", world).transform;
            Static("GroundTile", root, new Vector3(26, -0.12f, 16), 0, new Vector3(260, 1, 260));
            // the building itself, above and below the playable floors. Only the one the player is in is there
            var tower = New("Mordane Tower", world).transform; var arena = New("Halo Arena", world).transform;
            gm.skylines = new[] { tower.gameObject, arena.gameObject };
            Static("FacadeA", tower, new Vector3(26, 4.35f, 20), 0);
            Static("FacadeB", tower, new Vector3(26, 64.35f, 16), 0);
            Static("FacadeA", arena, new Vector3(26, -21, 16), 0);
            Static("FacadeB", arena, new Vector3(26, 34.4f, 16), 0);
            var rnd = new System.Random(42);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            string[] kinds = { "CityA", "CityB", "CityC", "CityD" };
            // the far side of the service street
            float x = -22;
            foreach (var k in new[] { "CityD", "CityA", "CityD", "CityB", "CityA" }) { Static(k, root, new Vector3(x + 10, 0, -11.5f), 0); x += 21; }
            for (int gx = -6; gx <= 7; gx++)
                for (int gz = -6; gz <= 7; gz++)
                {
                    var p = new Vector3(26 + gx * 32 + R(-5, 5), 0, 16 + gz * 32 + R(-5, 5));
                    if (p.x > -16 && p.x < 68 && p.z > -34 && p.z < 52) continue;
                    if (R(0, 1) < 0.12f) continue;
                    float s = R(0.85f, 1.35f);
                    Static(kinds[rnd.Next(4)], root, p, rnd.Next(4) * 90, new Vector3(s, R(0.8f, 1.5f), s));
                }
            // sky traffic
            var tr = New("Sky traffic", root).AddComponent<SkyTraffic>();
            var cars = new List<Transform>(); var a = new List<Vector3>(); var b = new List<Vector3>(); var sp = new List<float>();
            for (int i = 0; i < 34; i++)
            {
                float lane = new[] { -20f, -24f, 62f, 66f, 94f }[i % 5] + R(-1, 1), h = new[] { 22f, 48f, 78f, 118f, 136f }[rnd.Next(5)] + R(-3, 3);
                bool alongX = i % 2 == 0, back = rnd.Next(2) == 0;
                Vector3 p = alongX ? new Vector3(-170, h, lane) : new Vector3(lane - 4, h, -170), q = alongX ? new Vector3(220, h, lane) : new Vector3(lane - 4, h, 220);
                var c = Model("Car", tr.transform); foreach (var r in c.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                cars.Add(c.transform); a.Add(back ? q : p); b.Add(back ? p : q); sp.Add(R(14, 30));
            }
            tr.cars = cars.ToArray(); tr.from = a.ToArray(); tr.to = b.ToArray(); tr.speed = sp.ToArray();
        }

        static void Atmosphere(Transform world)
        {
            RenderSettings.skybox = mats["NightSky"];
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#2c3560"); RenderSettings.ambientEquatorColor = Hex("#2a2346"); RenderSettings.ambientGroundColor = Hex("#14121f");
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = Hex("#2b1840"); RenderSettings.fogDensity = 0.0062f;

            var moon = New("Moon", world).AddComponent<Light>(); moon.type = LightType.Directional; moon.color = Hex("#7f8dff"); moon.intensity = 0.45f; moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(48, 205, 0);

            // street and terrace lighting belongs to the floor it lights
            var gm = Object.FindAnyObjectByType<GameManager>();
            var f1 = gm.floors[0].transform; var f3 = gm.floors[2].transform;
            foreach (float x in new[] { 3.5f, 14.5f, 23f })
            {
                var l = New("Street lamp", f1, P(x, 0.75f, 4.6f)).AddComponent<Light>(); l.transform.localRotation = Quaternion.Euler(90, 0, 0);
                l.type = LightType.Spot; l.spotAngle = 120; l.innerSpotAngle = 40; l.range = 12; l.intensity = 60; l.color = Hex("#ffb469"); l.shadows = LightShadows.Soft;
            }
            Glimmer(f1, P(21.5f, 0.5f, 4.2f), Hex("#ff2a9d"), 22, 12); Glimmer(f1, P(4.5f, 0.4f, 5), Hex("#ffa52e"), 14, 11); Glimmer(f1, P(12.5f, 0.4f, 3.6f), Hex("#43ff9a"), 12, 10);
            Glimmer(f1, P(12, 3.3f, 3.4f), Hex("#22e6ff"), 14, 9); Glimmer(f1, P(8, 2, 3), Hex("#7a5cff"), 8, 9); Glimmer(f1, P(17.5f, 2.4f, 3), Hex("#7a5cff"), 8, 9);
            foreach (var (x, z, c) in new[] { (3f, 13.5f, "#22e6ff"), (9f, 14.5f, "#ff2a9d"), (15f, 13f, "#ffa52e"), (25f, 13f, "#ff2a9d") }) Glimmer(f3, P(x, z, 2.6f), Hex(c), 12, 11);

            foreach (var (f, p, s) in new[] { (f1, P(13, 2, 11), new Vector3(54, 1, 9)), (f3, P(13, 14, 11), new Vector3(54, 1, 9)) })
            {
                var g = New("Rain", f, p); var ps = g.AddComponent<ParticleSystem>(); g.transform.localRotation = Quaternion.Euler(90, 0, 0);
                var m = ps.main; m.startLifetime = 0.62f; m.startSpeed = 19; m.startSize = 0.018f; m.maxParticles = 2200; m.startColor = new Color(0.6f, 0.75f, 1, 0.34f); m.prewarm = true; m.loop = true;
                var e = ps.emission; e.rateOverTime = 2600; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(s.x, s.z, 0.5f);
                var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mats["Glow"]; r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 2;
            }

            for (int i = 0; i < gm.floors.Length; i++)
            {
                var rp = New("Reflection probe", gm.floors[i].transform, new Vector3(26, 2.2f, new[] { 20f, 15, 10, 14, 15 }[i])).AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Realtime; rp.refreshMode = ReflectionProbeRefreshMode.OnAwake; rp.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                rp.size = new Vector3(60, 12, 40); rp.resolution = 256; rp.intensity = 0.7f; rp.nearClipPlane = 0.2f; rp.farClipPlane = 160;
            }

            string vp = Gen + "NightProfile.asset";
            AssetDatabase.DeleteAsset(vp);
            var prof = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(prof, vp);
            T Fx<T>() where T : VolumeComponent { var v = prof.Add<T>(true); AssetDatabase.AddObjectToAsset(v, prof); return v; }
            var bloom = Fx<Bloom>(); bloom.threshold.value = 0.95f; bloom.intensity.value = 1.1f; bloom.scatter.value = 0.66f;
            Fx<Tonemapping>().mode.value = TonemappingMode.ACES;
            var ca = Fx<ColorAdjustments>(); ca.postExposure.value = 0.55f; ca.contrast.value = 8; ca.saturation.value = 12;
            var vi = Fx<Vignette>(); vi.intensity.value = 0.27f; vi.smoothness.value = 0.5f;
            Fx<ChromaticAberration>().intensity.value = 0.07f;
            var fg = Fx<FilmGrain>(); fg.intensity.value = 0.16f;
            EditorUtility.SetDirty(prof);
            var vol = new GameObject("Post processing").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = prof;
        }

        /// Where Wren's calls are filmed: her, a rack of humming hardware behind her, and three lights.
        static void WrenSet()
        {
            var set = New("Wren's hideout", null, new Vector3(0, -300, 0));
            var feed = set.AddComponent<WrenFeed>(); feed.model = Rigged("Wren", set.transform).transform;
            foreach (var (x, z, yaw) in new[] { (-0.75f, -1.7f, 8f), (0.45f, -1.9f, -6f), (1.5f, -1.6f, -20f) }) Model("ServerRack", set.transform, new Vector3(x, 0, z), yaw);
            Glimmer(set.transform, new Vector3(0.75f, 1.95f, 0.95f), Hex("#e8e4ff"), 0.75f, 4);
            Glimmer(set.transform, new Vector3(-0.85f, 1.8f, -0.55f), Hex("#ff3a5c"), 1.5f, 3);
            Glimmer(set.transform, new Vector3(0.75f, 1.9f, -0.6f), Hex("#5fd8ff"), 1.5f, 3);
            var c = New("Camera", set.transform, new Vector3(0.02f, 1.612f, 1.28f), 180).AddComponent<Camera>();
            c.fieldOfView = 18.5f; c.nearClipPlane = 0.1f; c.farClipPlane = 12; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Hex("#0b0910"); c.depth = -5;
            var cd = c.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.renderShadows = false;
            cd.requiresDepthOption = cd.requiresColorOption = CameraOverrideOption.Off;
            feed.cam = c;
        }

        static void Interface()
        {
            string tss = Gen + "Runtime.tss";
            if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
            string pp = Gen + "HudPanel.asset";
            var ps = AssetDatabase.LoadAssetAtPath<PanelSettings>(pp);
            if (!ps) { ps = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(ps, pp); }
            ps.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss);
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize; ps.referenceResolution = new Vector2Int(1920, 1080); ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; ps.match = 0.5f;
            EditorUtility.SetDirty(ps);
            WrenSet();
            var g = new GameObject("HUD"); var doc = g.AddComponent<UIDocument>(); doc.panelSettings = ps;
            g.AddComponent<Hud>().sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(Dir + "Hud.uss");
        }
    }
}

using System;
using AfterFiring.Domain;
using AfterFiring.Infrastructure;
using AfterFiring.StudioUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AfterFiring.Editor
{
    public static partial class StudioAuthoring
    {
        private const string Art = "Assets/Resources";
        private const float DeckHeight = 0.53f;

        [MenuItem("After Firing/Regenerate the Workshop")]
        public static void Generate()
        {
            CeramicAssetAuthoring.Generate();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = CreateCamera();
            CreateLighting();
            StudioHeatDisplay heat = BuildStudioLook();

            MeshRenderer sweep = CreateBackdrop();
            Transform wheel = CreateWheel(out MeshRenderer lamp);
            Mesh[] vessels = ReadVessels();
            MeshFilter vessel = CreateVessel(wheel, vessels[0], out MeshRenderer clay);
            MeshCollider collider = vessel.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = vessels[0];
            LineRenderer cursor = CreateBrushRing();

            StudioSurface surface = new GameObject("Workshop").AddComponent<StudioSurface>();
            surface.Configure(camera, wheel, vessel, collider, clay, sweep, lamp, cursor, vessels);
            surface.SetHeatDisplay(heat);
            SaveScene(scene, StudioScenes.Workshop);
            CreateSupportScenes();
        }

        public static void CreateSupportScenes()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject navigation = new GameObject("Touch and pointer navigation");
            navigation.AddComponent<EventSystem>();
            navigation.AddComponent<InputSystemUIInputModule>();
            var menus = new MenuAuthoring();
            menus.CreateHud();
            menus.CreateSettings();
            SaveScene(scene, StudioScenes.Interface);

            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateSound();
            SaveScene(scene, StudioScenes.Audio);

            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            menus.CreateMainMenu();
            SaveScene(scene, StudioScenes.Menu);

            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            menus.CreateShop();
            SaveScene(scene, StudioScenes.Shop);

            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StudioScope scope = new GameObject("Studio entry").AddComponent<StudioScope>();
            scope.autoRun = false;
            SaveScene(scene, StudioScenes.Entry);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(StudioScenes.Entry, true),
                new EditorBuildSettingsScene(StudioScenes.Menu, true),
                new EditorBuildSettingsScene(StudioScenes.Workshop, true),
                new EditorBuildSettingsScene(StudioScenes.Shop, true),
                new EditorBuildSettingsScene(StudioScenes.Interface, true),
                new EditorBuildSettingsScene(StudioScenes.Audio, true)
            };
            AssetDatabase.SaveAssets();
        }

        private static void SaveScene(Scene scene, string path)
        {
            EditorSceneManager.MarkSceneDirty(scene);

            if (EditorSceneManager.SaveScene(scene, path) == false)
            {
                throw new InvalidOperationException($"Could not save {path}.");
            }
        }

        private static Camera CreateCamera()
        {
            GameObject anchor = new GameObject("Ceramic portrait camera");
            anchor.tag = "MainCamera";
            Camera camera = anchor.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 3.04f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(24, 48, 65, 255);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.transform.position = new Vector3(0f, 4.71f, -12.6f);
            camera.transform.LookAt(new Vector3(0f, 1.05f, 0f));
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.allowMSAA = true;
            camera.allowHDR = true;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            anchor.AddComponent<AudioListener>();
            return camera;
        }

        private static void CreateLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color32(185, 164, 197, 255);
            RenderSettings.ambientIntensity = 0.76f;
            RenderSettings.reflectionIntensity = 0.32f;
            RenderSettings.fog = false;

            GameObject key = new GameObject("Softbox key");
            key.transform.rotation = Quaternion.Euler(43f, -32f, 0f);
            Light light = key.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color32(255, 233, 215, 255);
            light.intensity = 1.28f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.49f;
            light.shadowBias = 0.12f;
            light.shadowNormalBias = 0.31f;
        }

        private static MeshRenderer CreateBackdrop()
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Seamless studio sweep";
            floor.transform.localScale = new Vector3(12f, 1f, 12f);
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            MeshRenderer renderer = floor.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = ReadMaterial("Studio Sweep", "After Firing/Studio Sweep");
            renderer.sharedMaterial.SetTexture("_Cove", RequireAsset<Texture2D>(Art + "/Textures/Cove.png"));
            EditorUtility.SetDirty(renderer.sharedMaterial);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static Transform CreateWheel(out MeshRenderer lamp)
        {
            Transform stage = new GameObject("Ceramics wheel").transform;
            Material foot = ReadLit("Wheel plinth", new Color32(38, 48, 53, 255), 0.07f, 0.37f);
            Material enamel = ReadLit("Lavender enamel", new Color32(57, 100, 107, 255), 0.13f, 0.38f);
            Material aluminum = ReadLit("Brushed platter", new Color32(182, 183, 174, 255), 0.29f, 0.53f);
            Material bat = ReadLit("Porous throwing bat", new Color32(182, 154, 121, 255), 0.03f, 0.24f);
            Material rule = ReadLit("Foundry scale", new Color32(249, 210, 153, 255), 0.03f, 0.26f);

            AddWheelPart(stage, "Recessed rubber foot", foot, 1.23f, 0.035f, 0.14f, 0.025f);
            AddWheelPart(stage, "Powder coated base", enamel, 1.46f, 0.10f, 0.30f, 0.055f);
            AddWheelPart(stage, "Inset joint", foot, 1.38f, 0.29f, 0.34f, 0.016f);
            AddWheelPart(stage, "Rubber seal", foot, 1.23f, 0.34f, 0.39f, 0.012f);

            Transform head = new GameObject("Rotating head").transform;
            head.SetParent(stage, false);
            AddWheelPart(head, "Machined aluminum disc", aluminum, 1.39f, 0.38f, 0.48f, 0.031f);
            AddWheelPart(head, "Unglazed throwing bat", bat, 1.275f, 0.472f, DeckHeight, 0.024f);
            AddWheelTicks(head, rule);

            Material bulb = ReadMaterial("Kiln indicator", "Universal Render Pipeline/Unlit");
            bulb.SetColor("_BaseColor", new Color32(243, 211, 140, 255));
            GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            indicator.name = "Temperature pilot";
            indicator.transform.SetParent(stage, false);
            indicator.transform.localPosition = new Vector3(0.52f, 0.193f, -1.32f);
            indicator.transform.localScale = new Vector3(0.13f, 0.062f, 0.054f);
            Object.DestroyImmediate(indicator.GetComponent<Collider>());
            lamp = indicator.GetComponent<MeshRenderer>();
            lamp.sharedMaterial = bulb;
            return head;
        }

        private static void AddWheelTicks(Transform parent, Material material)
        {
            const string Label = "Engraved wheel scale";
            Mesh mesh = SaveWheelMesh(StudioWheelMesh.CreateScale(Label, DeckHeight + 0.001f), Label);
            MeshRenderer renderer = AddWheelMesh(parent, Label, mesh, material);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static void AddWheelPart(Transform parent, string label, Material material, float radius, float bottom,
            float top, float bevel)
        {
            Mesh authored = StudioWheelMesh.Create(label, radius, bottom, top, bevel);
            Mesh mesh = SaveWheelMesh(authored, label);
            MeshRenderer renderer = AddWheelMesh(parent, label, mesh, material);
            renderer.receiveShadows = true;
        }

        private static MeshRenderer AddWheelMesh(Transform parent, string label, Mesh mesh, Material material)
        {
            GameObject part = new GameObject(label);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static Mesh SaveWheelMesh(Mesh authored, string label)
        {
            string path = Art + "/Meshes/" + label.Replace(' ', '-') + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                AssetDatabase.CreateAsset(authored, path);
                return authored;
            }

            EditorUtility.CopySerialized(authored, mesh);
            Object.DestroyImmediate(authored);
            return mesh;
        }

        private static Mesh[] ReadVessels()
        {
            var vessels = new Mesh[(int)VesselForm.Bottle + 1];

            for (int i = 0; i < vessels.Length; i++)
            {
                VesselForm form = (VesselForm)i;
                vessels[i] = RequireAsset<Mesh>($"{Art}/Meshes/{form}.asset");
            }

            return vessels;
        }

        private static MeshFilter CreateVessel(Transform wheel, Mesh mesh, out MeshRenderer renderer)
        {
            GameObject vessel = new GameObject("Throw and glaze");
            vessel.transform.SetParent(wheel, false);
            vessel.transform.localPosition = Vector3.up * DeckHeight;
            MeshFilter filter = vessel.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            renderer = vessel.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = RequireAsset<Material>(Art + "/Materials/GlazedClay.mat");
            return filter;
        }

        private static LineRenderer CreateBrushRing()
        {
            GameObject brush = new GameObject("Surface contact");
            LineRenderer line = brush.AddComponent<LineRenderer>();
            line.enabled = false;
            line.positionCount = 36;
            line.loop = true;
            line.startWidth = 0.013f;
            line.endWidth = 0.013f;
            line.numCornerVertices = 2;
            line.sharedMaterial = ReadMaterial("Brush Ring", "After Firing/Brush Ring");
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.useWorldSpace = true;
            return line;
        }

        private static void CreateSound()
        {
            GameObject node = new GameObject("Recorded workshop and guitar");
            StudioSound sound = node.AddComponent<StudioSound>();
            AudioSource guitar = AddLoop(node, "Music/Romanza.ogg");
            AudioSource wheel = AddLoop(node, "Effects/Wheel.wav");
            AudioSource glaze = AddLoop(node, "Effects/Brush.wav");
            AudioSource cues = AddChannel(node, "Firing and delivery");
            AudioSource shore = AddLoop(node, "Ambience/Breakers.ogg");
            AudioSource buttons = AddChannel(node, "Interface");
            sound.SetUp(guitar, wheel, glaze, cues,
                RequireAsset<AudioClip>(Art + "/Audio/Effects/Kiln.wav"),
                RequireAsset<AudioClip>(Art + "/Audio/Effects/Cup.wav"), shore, buttons);
        }

        private static AudioSource AddChannel(GameObject root, string name)
        {
            GameObject node = new GameObject(name);
            node.transform.SetParent(root.transform, false);
            AudioSource source = node.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        private static AudioSource AddLoop(GameObject root, string filename)
        {
            AudioSource source = AddChannel(root, System.IO.Path.GetFileName(filename));
            source.clip = RequireAsset<AudioClip>(Art + "/Audio/" + filename);
            source.loop = true;
            source.playOnAwake = true;
            source.volume = 0f;
            return source;
        }

        private static Material ReadLit(string label, Color tint, float metal, float smoothness)
        {
            Material material = ReadMaterial(label, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material ReadMaterial(string label, string shaderName)
        {
            string path = Art + "/Materials/" + label + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    throw new InvalidOperationException("Missing workshop shader " + shaderName);
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        private static T RequireAsset<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new InvalidOperationException("Missing workshop asset " + path);
            }

            return asset;
        }
    }
}

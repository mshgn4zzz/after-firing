using System;
using AfterFiring.Infrastructure;
using AfterFiring.Presentation;
using AfterFiring.StudioUnity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AfterFiring.Editor
{
    public static class StudioAuthoring
    {
        private const string Root = "Assets/AfterFiring";
        private const string Art = Root + "/Art";
        private const string ScenePath = Root + "/Scenes/AfterFiring.unity";
        private const float DeckHeight = 0.53f;

        [MenuItem("After Firing/Regenerate the Workshop")]
        public static void Generate()
        {
            CeramicAssetAuthoring.Generate();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = CreateCamera();
            CreateLighting();

            MeshRenderer sweep = CreateBackdrop();
            Transform wheel = CreateWheel(out MeshRenderer lamp);
            Mesh[] vessels = ReadVessels();
            MeshFilter vessel = CreateVessel(wheel, vessels[0], out MeshRenderer clay);
            MeshCollider collider = vessel.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = vessels[0];
            LineRenderer cursor = CreateBrushRing();

            GameObject navigation = new GameObject("Touch and pointer navigation");
            navigation.AddComponent<EventSystem>();
            navigation.AddComponent<InputSystemUIInputModule>();
            StudioView hud = new GameObject("Order desk").AddComponent<StudioView>();
            GameObject workshop = new GameObject("Workshop");
            StudioSound sound = CreateSound(workshop.transform);
            StudioSurface surface = workshop.AddComponent<StudioSurface>();
            surface.Configure(camera, wheel, vessel, collider, clay, sweep, lamp, cursor, vessels, sound);
            StudioScope scope = workshop.AddComponent<StudioScope>();
            scope.SetUp(hud, surface, sound);

            EditorSceneManager.MarkSceneDirty(scene);
            if (EditorSceneManager.SaveScene(scene, ScenePath) == false)
            {
                throw new InvalidOperationException("The workshop scene could not be saved.");
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("After Firing workshop scene authored successfully.");
        }

        private static Camera CreateCamera()
        {
            GameObject anchor = new GameObject("Ceramic portrait camera");
            anchor.tag = "MainCamera";
            Camera camera = anchor.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 1.92f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(198, 180, 218, 255);
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            camera.transform.position = new Vector3(0f, 3.1f, -6.3f);
            camera.transform.LookAt(new Vector3(0f, 1.27f, 0f));
            camera.stereoTargetEye = StereoTargetEyeMask.None;
            camera.allowMSAA = true;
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
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static Transform CreateWheel(out MeshRenderer lamp)
        {
            Transform stage = new GameObject("Ceramics wheel").transform;
            Material foot = ReadLit("Wheel plinth", new Color32(88, 72, 105, 255), 0.07f, 0.37f);
            Material enamel = ReadLit("Lavender enamel", new Color32(145, 127, 165, 255), 0.13f, 0.38f);
            Material aluminum = ReadLit("Brushed platter", new Color32(196, 176, 175, 255), 0.29f, 0.53f);
            Material bat = ReadLit("Porous throwing bat", new Color32(198, 172, 142, 255), 0.03f, 0.24f);
            Material rule = ReadLit("Foundry scale", new Color32(228, 201, 168, 255), 0.03f, 0.26f);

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
            const int MarkCount = 32;
            for (int index = 0; index < MarkCount; index++)
            {
                float angle = 2f * Mathf.PI * index / MarkCount;
                float length = 0.042f;
                if (index % 4 == 0)
                {
                    length = 0.084f;
                }

                GameObject tick = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tick.name = "Index mark";
                tick.transform.SetParent(parent, false);
                tick.transform.localPosition = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * 1.20f;
                tick.transform.localPosition += Vector3.up * (DeckHeight + 0.001f);
                tick.transform.localRotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
                tick.transform.localScale = new Vector3(0.010f, 0.002f, length);
                Object.DestroyImmediate(tick.GetComponent<Collider>());
                MeshRenderer renderer = tick.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        private static void AddWheelPart(Transform parent, string label, Material material, float radius, float bottom,
            float top, float bevel)
        {
            Mesh authored = StudioWheelMesh.Create(label, radius, bottom, top, bevel);
            string path = Art + "/Meshes/" + label.Replace(' ', '-') + ".asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                AssetDatabase.CreateAsset(authored, path);
                mesh = authored;
            }
            else
            {
                EditorUtility.CopySerialized(authored, mesh);
                Object.DestroyImmediate(authored);
            }

            GameObject part = new GameObject(label);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.receiveShadows = true;
        }

        private static Mesh[] ReadVessels()
        {
            return new[]
            {
                RequireAsset<Mesh>(Art + "/Meshes/Cup.asset"),
                RequireAsset<Mesh>(Art + "/Meshes/Bowl.asset"),
                RequireAsset<Mesh>(Art + "/Meshes/Vase.asset")
            };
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

        private static StudioSound CreateSound(Transform root)
        {
            GameObject node = new GameObject("Recorded workshop and guitar");
            node.transform.SetParent(root, false);
            StudioSound sound = node.AddComponent<StudioSound>();
            AudioSource guitar = AddLoop(node, "Romanza.ogg", 0.21f);
            AudioSource wheel = AddLoop(node, "Wheel.wav", 0f);
            AudioSource glaze = AddLoop(node, "Brush.wav", 0f);
            AudioSource cues = node.AddComponent<AudioSource>();
            cues.playOnAwake = false;
            sound.SetUp(guitar, wheel, glaze, cues,
                RequireAsset<AudioClip>(Art + "/Audio/Kiln.wav"),
                RequireAsset<AudioClip>(Art + "/Audio/Cup.wav"));
            return sound;
        }

        private static AudioSource AddLoop(GameObject root, string filename, float volume)
        {
            GameObject node = new GameObject(filename);
            node.transform.SetParent(root.transform, false);
            AudioSource source = node.AddComponent<AudioSource>();
            source.clip = RequireAsset<AudioClip>(Art + "/Audio/" + filename);
            source.loop = true;
            source.playOnAwake = true;
            source.volume = volume;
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

using AfterFiring.StudioUnity;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace AfterFiring.Editor
{
    public static partial class StudioAuthoring
    {
        private const string TransferPath = Art + "/Hud/Resources/AfterFiringHud/WorkshopTransfers.png";
        private const string GlowAssetPath = Art + "/Textures/Kiln Glow.asset";

        private static StudioHeatDisplay BuildStudioLook()
        {
            GameObject atmosphere = new GameObject("Studio colour and kiln warmth");
            Volume studio = atmosphere.AddComponent<Volume>();
            studio.isGlobal = true;
            studio.sharedProfile = ReadStudioGrade();

            GameObject kilnLayer = new GameObject("Kiln atmosphere");
            kilnLayer.transform.SetParent(atmosphere.transform, false);
            Volume firing = kilnLayer.AddComponent<Volume>();
            firing.isGlobal = true;
            firing.priority = 2f;
            firing.weight = 0f;
            firing.enabled = false;
            firing.sharedProfile = ReadFiringGrade();

            SpriteRenderer glow = BuildKilnGlow(kilnLayer.transform);
            ParticleSystem flecks = BuildKilnFlecks(kilnLayer.transform);
            StudioHeatDisplay display = kilnLayer.AddComponent<StudioHeatDisplay>();
            display.SetUp(glow, flecks, firing);
            return display;
        }

        private static SpriteRenderer BuildKilnGlow(Transform parent)
        {
            Sprite sprite = ReadKilnSprite();
            GameObject lamp = new GameObject("Diffused kiln window");
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = new Vector3(0f, 1.32f, 1.34f);
            lamp.transform.localScale = Vector3.one * (4.7f / sprite.bounds.size.x);
            SpriteRenderer renderer = lamp.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = ReadMaterial("Diffuse kiln transfer", "After Firing/Kiln Halo");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
            return renderer;
        }

        private static Sprite ReadKilnSprite()
        {
            Texture2D texture = RequireAsset<Texture2D>(TransferPath);
            Rect region = Rect.MinMaxRect(texture.width * 0.54f, texture.height * 0.085f,
                texture.width * 0.942f, texture.height * 0.43f);
            Sprite saved = AssetDatabase.LoadAssetAtPath<Sprite>(GlowAssetPath);
            if (saved != null && saved.rect == region && saved.texture == texture)
            {
                return saved;
            }

            Sprite generated = Sprite.Create(texture, region, Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
            generated.name = "Kiln glow";
            if (saved == null)
            {
                AssetDatabase.CreateAsset(generated, GlowAssetPath);
                return generated;
            }

            EditorUtility.CopySerialized(generated, saved);
            Object.DestroyImmediate(generated);
            return saved;
        }

        private static ParticleSystem BuildKilnFlecks(Transform parent)
        {
            GameObject emitter = new GameObject("Warm air flecks");
            emitter.transform.SetParent(parent, false);
            emitter.transform.localPosition = new Vector3(0f, 0.67f, 0.31f);
            emitter.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem flecks = emitter.AddComponent<ParticleSystem>();
            flecks.randomSeed = 1410;
            flecks.useAutoRandomSeed = false;
            ParticleSystem.MainModule main = flecks.main;
            main.duration = 6f;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = 24;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.23f, 0.61f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 3.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.016f, 0.044f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);

            ParticleSystem.EmissionModule emission = flecks.emission;
            emission.rateOverTime = 8f;
            ParticleSystem.ShapeModule shape = flecks.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2.7f, 0.45f, 0.4f);

            Gradient envelope = new Gradient();
            envelope.SetKeys(new[]
            {
                new GradientColorKey(new Color32(255, 215, 136, 255), 0f),
                new GradientColorKey(new Color32(238, 134, 87, 255), 1f)
            }, new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.89f, 0.21f),
                new GradientAlphaKey(0f, 1f)
            });
            ParticleSystem.ColorOverLifetimeModule color = flecks.colorOverLifetime;
            color.enabled = true;
            color.color = envelope;

            ParticleSystemRenderer renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ReadMaterial("Kiln flecks", "After Firing/Kiln Fleck");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return flecks;
        }

        private static VolumeProfile ReadStudioGrade()
        {
            VolumeProfile profile = ReadProfile("Studio Grade");
            Tonemapping tonemapping = ReadOverride<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.Neutral);
            ColorAdjustments grade = ReadOverride<ColorAdjustments>(profile);
            grade.postExposure.Override(0.12f);
            grade.contrast.Override(7f);
            grade.saturation.Override(4f);
            Vignette falloff = ReadOverride<Vignette>(profile);
            falloff.intensity.Override(0.13f);
            falloff.smoothness.Override(0.61f);
            falloff.color.Override(new Color(0.39f, 0.32f, 0.40f));
            Bloom bloom = ReadOverride<Bloom>(profile);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.19f);
            bloom.scatter.Override(0.59f);
            bloom.maxIterations.Override(3);
            return profile;
        }

        private static VolumeProfile ReadFiringGrade()
        {
            VolumeProfile profile = ReadProfile("Kiln Grade");
            Bloom bloom = ReadOverride<Bloom>(profile);
            bloom.threshold.Override(0.74f);
            bloom.intensity.Override(0.39f);
            bloom.scatter.Override(0.69f);
            bloom.maxIterations.Override(3);
            return profile;
        }

        private static VolumeProfile ReadProfile(string name)
        {
            string path = Art + "/" + name + ".asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T ReadOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet(out T settings) == false)
            {
                settings = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(settings, profile);
            }

            settings.active = true;
            EditorUtility.SetDirty(settings);
            return settings;
        }
    }
}

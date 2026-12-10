using UnityEditor;
using UnityEngine;

namespace AfterFiring.Editor
{
    public static class CeramicAssetAuthoring
    {
        private const string Art = "Assets/AfterFiring/Art";

        [MenuItem("After Firing/Regenerate Ceramic Assets")]
        public static void Generate()
        {
            EnsureFolder("Meshes");
            EnsureFolder("Textures");
            EnsureFolder("Materials");
            SaveMesh("Cup", CreateCup());
            SaveMesh("Bowl", CreateBowl());
            SaveMesh("Vase", CreateVase());
            Texture2D grain = CeramicGrainAuthoring.Generate(Art + "/Textures/ClayGrain.png");
            SaveMaterial(grain);
            AssetDatabase.SaveAssets();
        }

        private static Mesh CreateCup()
        {
            CeramicMeshBuilder builder = new CeramicMeshBuilder();
            Vector2[] profile =
            {
                new(0f, .059f), new(.38f, .059f), new(.443f, .048f), new(.444f, .021f),
                new(.468f, .006f), new(.507f, .006f), new(.528f, .026f), new(.533f, .092f),
                new(.572f, .115f), new(.628f, .153f), new(.675f, .231f), new(.711f, .340f),
                new(.738f, .480f), new(.752f, .650f), new(.756f, .837f), new(.746f, 1.029f),
                new(.744f, 1.213f), new(.758f, 1.392f), new(.776f, 1.507f), new(.785f, 1.585f),
                new(.783f, 1.621f), new(.764f, 1.647f), new(.737f, 1.642f), new(.716f, 1.618f),
                new(.713f, 1.566f), new(.697f, 1.405f), new(.685f, 1.216f), new(.686f, 1.025f),
                new(.696f, .825f), new(.687f, .653f), new(.660f, .479f), new(.609f, .339f),
                new(.528f, .260f), new(.410f, .236f), new(.22f, .232f), new(0f, .232f)
            };
            builder.AddVessel(profile, 6, 21, 1.65f);
            builder.AddHandle(new Vector2[]
            {
                new(.722f, 1.324f), new(.844f, 1.356f), new(1.039f, 1.349f), new(1.177f, 1.257f),
                new(1.238f, 1.113f), new(1.222f, .940f), new(1.122f, .788f), new(.954f, .670f),
                new(.792f, .595f), new(.711f, .559f)
            });
            return builder.Build("Cup");
        }

        private static Mesh CreateBowl()
        {
            CeramicMeshBuilder builder = new CeramicMeshBuilder();
            Vector2[] profile =
            {
                new(0f, .066f), new(.409f, .066f), new(.454f, .054f), new(.456f, .023f),
                new(.472f, .007f), new(.522f, .007f), new(.551f, .029f), new(.555f, .103f),
                new(.624f, .139f), new(.700f, .181f), new(.779f, .243f), new(.861f, .322f),
                new(.937f, .420f), new(1.005f, .533f), new(1.060f, .656f), new(1.104f, .783f),
                new(1.139f, .907f), new(1.152f, 1.015f), new(1.156f, 1.118f), new(1.151f, 1.171f),
                new(1.127f, 1.198f), new(1.105f, 1.188f), new(1.088f, 1.163f), new(1.083f, 1.110f),
                new(1.075f, 1.013f), new(1.050f, .904f), new(1.009f, .789f), new(.957f, .672f),
                new(.889f, .552f), new(.798f, .438f), new(.682f, .334f), new(.555f, .263f),
                new(.417f, .227f), new(.224f, .221f), new(0f, .220f)
            };
            builder.AddVessel(profile, 6, 20, 1.20f);
            return builder.Build("Bowl");
        }

        private static Mesh CreateVase()
        {
            CeramicMeshBuilder builder = new CeramicMeshBuilder();
            Vector2[] profile =
            {
                new(0f, .057f), new(.34f, .057f), new(.391f, .049f), new(.393f, .027f),
                new(.406f, .007f), new(.448f, .007f), new(.470f, .026f), new(.479f, .085f),
                new(.544f, .131f), new(.627f, .208f), new(.709f, .321f), new(.771f, .470f),
                new(.804f, .647f), new(.802f, .828f), new(.765f, 1.017f), new(.688f, 1.199f),
                new(.579f, 1.376f), new(.457f, 1.510f), new(.356f, 1.621f), new(.291f, 1.731f),
                new(.277f, 1.831f), new(.294f, 1.948f), new(.321f, 2.035f), new(.342f, 2.096f),
                new(.336f, 2.132f), new(.312f, 2.151f), new(.284f, 2.144f), new(.264f, 2.121f),
                new(.262f, 2.081f), new(.239f, 2.026f), new(.222f, 1.952f), new(.206f, 1.830f),
                new(.226f, 1.702f), new(.308f, 1.566f), new(.414f, 1.458f), new(.526f, 1.332f),
                new(.625f, 1.162f), new(.693f, .979f), new(.723f, .801f), new(.725f, .653f),
                new(.697f, .514f), new(.639f, .389f), new(.532f, .281f), new(.385f, .237f),
                new(.169f, .227f), new(0f, .226f)
            };
            builder.AddVessel(profile, 6, 25, 2.15f);
            return builder.Build("Vase");
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(Art + "/" + folder) == false)
            {
                AssetDatabase.CreateFolder(Art, folder);
            }
        }

        private static void SaveMesh(string name, Mesh mesh)
        {
            string path = Art + "/Meshes/" + name + ".asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return;
            }

            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
        }

        private static void SaveMaterial(Texture2D grain)
        {
            Shader shader = Shader.Find("After Firing/Glazed Clay");
            if (shader == null)
            {
                throw new System.InvalidOperationException("The Glazed Clay shader was not imported.");
            }

            string path = Art + "/Materials/GlazedClay.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_Microstructure", grain);
            EditorUtility.SetDirty(material);
        }
    }
}

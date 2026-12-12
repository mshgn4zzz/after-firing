using UnityEditor;
using UnityEngine;

namespace AfterFiring.Editor
{
    public static partial class CeramicAssetAuthoring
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
            GenerateCoastalForms();
            Texture2D grain = CeramicGrainAuthoring.Generate(Art + "/Textures/ClayGrain.png");
            SaveMaterial(grain);
            AssetDatabase.SaveAssets();
        }

        public static void GenerateCoastalForms()
        {
            SaveMesh("Tumbler", CreateTumbler());
            SaveMesh("BudVase", CreateBudVase());
            GenerateTableware();
        }

        public static void GenerateTableware()
        {
            EnsureFolder("Meshes");
            SaveMesh("Pitcher", CreatePitcher());
            SaveMesh("Goblet", CreateGoblet());
            SaveMesh("Jar", CreateJar());
            GenerateTeaService();
        }

        private static Mesh CreateTumbler()
        {
            var builder = new CeramicMeshBuilder();
            Vector2[] profile =
            {
                new(0f, .05f), new(.40f, .05f), new(.48f, .006f), new(.52f, .006f),
                new(.54f, .06f), new(.55f, .21f), new(.60f, .55f), new(.63f, .9f),
                new(.66f, 1.34f), new(.69f, 1.72f), new(.72f, 1.91f), new(.72f, 1.96f),
                new(.69f, 1.98f), new(.66f, 1.96f), new(.64f, 1.85f), new(.59f, 1.3f),
                new(.56f, .9f), new(.52f, .54f), new(.47f, .26f), new(.38f, .18f), new(0f, .18f)
            };

            builder.AddVessel(profile, 4, 12, 1.98f);
            return builder.Build("Tumbler");
        }

        private static Mesh CreateBudVase()
        {
            var builder = new CeramicMeshBuilder();
            Vector2[] profile =
            {
                new(0f, .06f), new(.42f, .06f), new(.45f, .005f), new(.50f, .005f),
                new(.55f, .074f), new(.75f, .18f), new(.94f, .37f), new(1.02f, .6f),
                new(1.00f, .81f), new(.88f, 1.04f), new(.68f, 1.2f), new(.46f, 1.32f),
                new(.38f, 1.42f), new(.40f, 1.52f), new(.48f, 1.63f), new(.48f, 1.68f),
                new(.44f, 1.70f), new(.40f, 1.67f), new(.31f, 1.50f), new(.31f, 1.38f),
                new(.44f, 1.22f), new(.74f, 1.06f), new(.90f, .8f), new(.91f, .59f),
                new(.81f, .38f), new(.57f, .22f), new(0f, .2f)
            };

            builder.AddVessel(profile, 4, 16, 1.7f);
            return builder.Build("BudVase");
        }

        private static Mesh CreatePitcher()
        {
            const float Height = 2.10f;
            var builder = new CeramicMeshBuilder();
            Vector2[] profile =
            {
                new(0f, .058f), new(.40f, .058f), new(.46f, .015f), new(.52f, .008f),
                new(.55f, .032f), new(.56f, .102f), new(.63f, .168f), new(.719f, .282f),
                new(.806f, .461f), new(.858f, .68f), new(.87f, .886f), new(.842f, 1.084f),
                new(.766f, 1.286f), new(.65f, 1.475f), new(.55f, 1.621f), new(.512f, 1.764f),
                new(.536f, 1.902f), new(.596f, 1.998f), new(.647f, 2.054f), new(.643f, 2.085f),
                new(.618f, Height), new(.589f, 2.084f), new(.54f, 2.024f), new(.468f, 1.912f),
                new(.44f, 1.756f), new(.475f, 1.593f), new(.584f, 1.431f), new(.689f, 1.25f),
                new(.758f, 1.069f), new(.788f, .89f), new(.777f, .696f), new(.726f, .49f),
                new(.632f, .315f), new(.51f, .217f), new(.365f, .191f), new(0f, .19f)
            };
            Vector2[] handle =
            {
                new(.49f, 1.875f), new(.641f, 1.87f), new(.865f, 1.9f), new(1.09f, 1.854f),
                new(1.247f, 1.695f), new(1.295f, 1.46f), new(1.257f, 1.212f), new(1.167f, .977f),
                new(1.063f, .766f), new(.966f, .569f), new(.873f, .418f), new(.758f, .446f)
            };

            builder.AddVessel(profile, 4, 20, Height);
            builder.AddHandle(handle);
            Mesh pitcher = builder.Build("Pitcher");
            ShapeSpout(pitcher, Height);
            return pitcher;
        }

        private static void ShapeSpout(Mesh pitcher, float height)
        {
            const float Length = .256f;
            const float HalfWidth = .32f;
            const float Rise = .34f;
            Vector3[] vertices = pitcher.vertices;
            Vector3[] normals = pitcher.normals;

            for (int index = 0; index < vertices.Length; index++)
            {
                Vector3 point = vertices[index];

                if (point.x >= 0f || point.y <= height - Rise || Mathf.Abs(point.z) >= HalfWidth)
                {
                    continue;
                }

                float across = point.z / HalfWidth;
                float along = (point.y - height + Rise) / Rise;
                float taper = 1f - across * across;
                float pull = Length * along * taper;
                Vector3 normal = normals[index];
                vertices[index].x -= pull * along * taper;
                normal.y += normal.x * 2f * pull * taper / Rise;
                normal.z -= normal.x * 4f * pull * across * along / HalfWidth;
                normals[index] = normal.normalized;
            }

            pitcher.vertices = vertices;
            pitcher.normals = normals;
            pitcher.RecalculateBounds();
        }

        private static Mesh CreateGoblet()
        {
            var builder = new CeramicMeshBuilder();
            Vector2[] profile =
            {
                new(0f, .048f), new(.33f, .048f), new(.46f, .016f), new(.54f, .008f),
                new(.578f, .027f), new(.57f, .068f), new(.466f, .113f), new(.302f, .151f),
                new(.187f, .206f), new(.15f, .278f), new(.154f, .364f), new(.207f, .434f),
                new(.354f, .516f), new(.527f, .621f), new(.685f, .755f), new(.785f, .924f),
                new(.829f, 1.127f), new(.825f, 1.34f), new(.79f, 1.53f), new(.762f, 1.731f),
                new(.786f, 1.891f), new(.831f, 1.988f), new(.832f, 2.022f), new(.805f, 2.04f),
                new(.773f, 2.025f), new(.724f, 1.915f), new(.696f, 1.731f), new(.72f, 1.52f),
                new(.754f, 1.32f), new(.756f, 1.137f), new(.72f, .967f), new(.621f, .807f),
                new(.465f, .69f), new(.255f, .607f), new(0f, .59f)
            };

            builder.AddVessel(profile, 8, 23, 2.04f);
            return builder.Build("Goblet");
        }

        private static Mesh CreateJar()
        {
            var builder = new CeramicMeshBuilder();
            Vector2[] profile =
            {
                new(0f, .058f), new(.57f, .058f), new(.648f, .015f), new(.723f, .008f),
                new(.76f, .031f), new(.771f, .091f), new(.825f, .131f), new(.942f, .19f),
                new(1.016f, .288f), new(1.051f, .45f), new(1.06f, .715f), new(1.049f, .945f),
                new(1.003f, 1.066f), new(.901f, 1.16f), new(.766f, 1.218f), new(.697f, 1.27f),
                new(.696f, 1.33f), new(.768f, 1.36f), new(.801f, 1.406f), new(.796f, 1.45f),
                new(.758f, 1.48f), new(.694f, 1.486f), new(.647f, 1.469f), new(.628f, 1.427f),
                new(.617f, 1.322f), new(.635f, 1.233f), new(.71f, 1.165f), new(.847f, 1.098f),
                new(.941f, 1.016f), new(.969f, .918f), new(.98f, .711f), new(.968f, .469f),
                new(.93f, .325f), new(.848f, .246f), new(.683f, .207f), new(0f, .202f)
            };

            builder.AddVessel(profile, 4, 21, 1.486f);
            return builder.Build("Jar");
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

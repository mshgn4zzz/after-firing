using System.IO;
using UnityEditor;
using UnityEngine;

namespace AfterFiring.Editor
{
    public static class CeramicGrainAuthoring
    {
        private const int Resolution = 256;
        private const int CellCount = 10;
        private const int SpeckleSeed = 44063;

        public static Texture2D Generate(string path)
        {
            Texture2D grain = new(Resolution, Resolution, TextureFormat.RGBA32, false, true);
            grain.SetPixels32(CreatePixels());
            grain.Apply(false, false);
            File.WriteAllBytes(path, grain.EncodeToPNG());
            Object.DestroyImmediate(grain);

            AssetDatabase.ImportAsset(path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new System.InvalidOperationException($"Could not import ceramic microstructure at {path}.");
            }

            importer.sRGBTexture = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.anisoLevel = 2;
            importer.SaveAndReimport();

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                throw new System.InvalidOperationException($"Could not load ceramic microstructure at {path}.");
            }

            return texture;
        }

        private static Color32[] CreatePixels()
        {
            Color32[] pixels = new Color32[Resolution * Resolution];
            System.Random random = new(SpeckleSeed);
            Vector2[] cells = new Vector2[CellCount * CellCount];
            for (int index = 0; index < cells.Length; index++)
            {
                float x = .19f + .62f * (float)random.NextDouble();
                float y = .19f + .62f * (float)random.NextDouble();
                cells[index] = new Vector2(x, y);
            }

            for (int row = 0; row < Resolution; row++)
            {
                for (int column = 0; column < Resolution; column++)
                {
                    float x = (column + .5f) * CellCount / Resolution;
                    float y = (row + .5f) * CellCount / Resolution;
                    float grain = (float)random.NextDouble();
                    float speckle = Mathf.Pow((float)random.NextDouble(), 19f);
                    float crack = SampleCrack(cells, x, y);
                    pixels[row * Resolution + column] = new Color32(
                        ToByte(grain), ToByte(speckle), ToByte(crack), byte.MaxValue);
                }
            }

            return pixels;
        }

        private static float SampleCrack(Vector2[] cells, float x, float y)
        {
            int gridX = Mathf.FloorToInt(x);
            int gridY = Mathf.FloorToInt(y);
            float nearest = float.MaxValue;
            float next = float.MaxValue;
            Vector2 position = new(x, y);
            Vector2 nearestPoint = Vector2.zero;
            Vector2 nextPoint = Vector2.zero;

            for (int row = gridY - 1; row <= gridY + 1; row++)
            {
                for (int column = gridX - 1; column <= gridX + 1; column++)
                {
                    int wrappedColumn = (column + CellCount) % CellCount;
                    int wrappedRow = (row + CellCount) % CellCount;
                    Vector2 jitter = cells[wrappedRow * CellCount + wrappedColumn];
                    Vector2 site = new Vector2(column, row) + jitter;
                    float distance = (site - position).sqrMagnitude;
                    if (distance < nearest)
                    {
                        next = nearest;
                        nextPoint = nearestPoint;
                        nearest = distance;
                        nearestPoint = site;
                    }
                    else if (distance < next)
                    {
                        next = distance;
                        nextPoint = site;
                    }
                }
            }

            float distanceToEdge = (next - nearest) / (2f * (nextPoint - nearestPoint).magnitude);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.015f, .058f, distanceToEdge));
        }

        private static byte ToByte(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * byte.MaxValue);
        }
    }
}

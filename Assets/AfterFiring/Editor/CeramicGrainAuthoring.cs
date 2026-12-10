using System.IO;
using UnityEditor;
using UnityEngine;

namespace AfterFiring.Editor
{
    public static class CeramicGrainAuthoring
    {
        private const int Resolution = 256;
        private const int CellCount = 14;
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
                float x = .12f + .76f * (float)random.NextDouble();
                float y = .12f + .76f * (float)random.NextDouble();
                cells[index] = new Vector2(x, y);
            }

            for (int row = 0; row < Resolution; row++)
            {
                for (int column = 0; column < Resolution; column++)
                {
                    float u = (column + .5f) / Resolution;
                    float v = (row + .5f) / Resolution;
                    Vector2 position = WarpCrackle(u, v);
                    float clay = .5f + .16f * SampleWave(3f * u + 2f * v)
                        + .14f * SampleWave(9f * u - 5f * v + .24f)
                        + .12f * ((float)random.NextDouble() - .5f);
                    float pore = Mathf.Pow((float)random.NextDouble(), 12f) * (.54f + .46f * clay);
                    float crack = SampleCrack(cells, position) * (.32f + .68f * clay);
                    pixels[row * Resolution + column] = new Color32(
                        ToByte(clay), ToByte(pore), ToByte(crack), byte.MaxValue);
                }
            }

            return pixels;
        }

        private static Vector2 WarpCrackle(float u, float v)
        {
            float x = u * CellCount + .19f * SampleWave(4f * u - 3f * v)
                + .10f * SampleWave(8f * u + 9f * v);
            float y = v * CellCount + .20f * SampleWave(2f * u + 5f * v + .31f)
                + .09f * SampleWave(11f * u - 7f * v);
            return new Vector2(x, y);
        }

        private static float SampleWave(float cycles)
        {
            return Mathf.Sin(cycles * (2f * Mathf.PI));
        }

        private static float SampleCrack(Vector2[] cells, Vector2 position)
        {
            int gridX = Mathf.FloorToInt(position.x);
            int gridY = Mathf.FloorToInt(position.y);
            float nearest = float.MaxValue;
            Vector2 nearestPoint = Vector2.zero;
            int nearestRow = 0;
            int nearestColumn = 0;
            for (int row = gridY - 1; row <= gridY + 1; row++)
            {
                for (int column = gridX - 1; column <= gridX + 1; column++)
                {
                    Vector2 site = ReadSite(cells, column, row);
                    float distance = (site - position).sqrMagnitude;
                    if (distance < nearest)
                    {
                        nearest = distance;
                        nearestPoint = site;
                        nearestRow = row;
                        nearestColumn = column;
                    }
                }
            }

            float distanceToEdge = float.MaxValue;
            for (int row = gridY - 1; row <= gridY + 1; row++)
            {
                for (int column = gridX - 1; column <= gridX + 1; column++)
                {
                    if (row == nearestRow && column == nearestColumn)
                    {
                        continue;
                    }

                    Vector2 site = ReadSite(cells, column, row);
                    Vector2 midpoint = (site + nearestPoint) * .5f;
                    Vector2 normal = (site - nearestPoint).normalized;
                    float distance = Vector2.Dot(midpoint - position, normal);
                    distanceToEdge = Mathf.Min(distance, distanceToEdge);
                }
            }

            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.013f, .059f, distanceToEdge));
        }

        private static Vector2 ReadSite(Vector2[] cells, int column, int row)
        {
            int wrappedColumn = (column + CellCount) % CellCount;
            int wrappedRow = (row + CellCount) % CellCount;
            return new Vector2(column, row) + cells[wrappedRow * CellCount + wrappedColumn];
        }

        private static byte ToByte(float value)
        {
            return (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * byte.MaxValue);
        }
    }
}

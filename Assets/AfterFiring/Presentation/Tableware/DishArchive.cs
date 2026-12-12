using System;
using System.Collections.Generic;
using System.IO;
using AfterFiring.Application;
using UnityEngine;
using UnityEngine.Rendering;
using Engine = UnityEngine.Application;
using Object = UnityEngine.Object;

namespace AfterFiring.Presentation
{
    public class DishArchive : IDisposable
    {
        private const int SmallSize = 192;
        private const int PreviewSize = 576;

        private readonly Dictionary<int, Texture> _thumbnails = new Dictionary<int, Texture>();
        private readonly string _folder;
        private Texture _preview;

        public DishArchive()
        {
            _folder = Path.Combine(Engine.persistentDataPath, "Tableware");

#if UNITY_EDITOR
            if (Engine.isBatchMode)
            {
                _folder = Path.Combine(Engine.temporaryCachePath, "Tableware-QA-" + Guid.NewGuid().ToString("N"));
            }
#endif
        }

        public void Dispose()
        {
            ClearPreviews();

#if UNITY_EDITOR
            if (Engine.isBatchMode && Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
#endif
        }

        public void ClearPreviews()
        {
            foreach (Texture image in _thumbnails.Values)
            {
                Object.Destroy(image);
            }

            _thumbnails.Clear();
            ClearDetail();
        }

        public bool Store(TableSession table, RenderTexture piece)
        {
            string path = GetPath(table.Set, table.Order);
            bool isSaved = TryStoreImage(piece, path);

            if (isSaved)
            {
                RenderTexture small = RenderTexture.GetTemporary(SmallSize, SmallSize, 0,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                RenderTexture previous = RenderTexture.active;

                try
                {
                    Graphics.Blit(piece, small);
                    TryStoreImage(small, GetPath(table.Set, table.Order, true));
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(small);
                }

                ClearPreviews();
            }

            return isSaved;
        }

        public bool Export(TableSession table, Camera camera)
        {
            if (camera == null)
            {
                return false;
            }

            string filename = $"Set-{table.Set + 1}-piece-{table.Order + 1}-{DateTime.Now:yyyyMMdd-HHmmssfff}.png";
            string path = Path.Combine(_folder, "Photos", filename);
            RenderTexture portrait = RenderTexture.GetTemporary(1080, 1200, 24,
                RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            RenderTexture original = camera.targetTexture;
            float zoom = camera.orthographicSize;

            try
            {
                var request = new RenderPipeline.StandardRequest { destination = portrait };

                if (RenderPipeline.SupportsRenderRequest(camera, request) == false)
                {
                    return false;
                }

                camera.targetTexture = portrait;
                camera.orthographicSize = 2.155f;
                RenderPipeline.SubmitRenderRequest(camera, request);

                if (TryStoreImage(portrait, path))
                {
                    Debug.Log($"Saved dish photo to {path}");
                    return true;
                }

                return false;
            }
            finally
            {
                camera.orthographicSize = zoom;
                camera.targetTexture = original;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(portrait);
            }
        }

        public Texture GetThumbnail(int set, int completed, DishPrinter printer)
        {
            if (_thumbnails.TryGetValue(set, out Texture thumb))
            {
                return thumb;
            }

            thumb = ReadOrDraw(set, completed - 1, printer, SmallSize, true);
            _thumbnails.Add(set, thumb);
            return thumb;
        }

        public Texture GetPreview(int set, int order, DishPrinter printer)
        {
            ClearDetail();
            _preview = ReadOrDraw(set, order, printer, PreviewSize, false);
            return _preview;
        }

        private static bool TryStoreImage(RenderTexture source, string path)
        {
            RenderTexture previous = RenderTexture.active;
            var image = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);

            try
            {
                RenderTexture.active = source;
                image.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0, false);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                byte[] png = image.EncodeToPNG();
                string temporary = path + ".tmp";
                File.WriteAllBytes(temporary, png);

                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }

                return true;
            }
            catch (Exception exception) when (IsStorageError(exception))
            {
                Debug.LogWarning($"Could not save dish photo. {exception.Message}");
                return false;
            }
            finally
            {
                RenderTexture.active = previous;
                Object.Destroy(image);
            }
        }

        private static bool IsStorageError(Exception exception)
        {
            return exception is IOException || exception is UnauthorizedAccessException ||
                exception is NotSupportedException;
        }

        private Texture ReadOrDraw(int set, int index, DishPrinter printer, int size, bool isSmall)
        {
            string file = GetPath(set, index, isSmall);

            if (index >= 0 && File.Exists(file))
            {
                var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);

                try
                {
                    if (image.LoadImage(File.ReadAllBytes(file), true))
                    {
                        return image;
                    }
                }
                catch (Exception exception) when (IsStorageError(exception))
                {
                    Debug.LogWarning($"Could not open dish photo. {exception.Message}");
                }

                Object.Destroy(image);
            }

            var target = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.wrapMode = TextureWrapMode.Clamp;
            printer.DrawMedallion(set, target);
            return target;
        }

        private void ClearDetail()
        {
            if (_preview != null)
            {
                Object.Destroy(_preview);
                _preview = null;
            }
        }

        private string GetPath(int set, int order, bool isSmall = false)
        {
            string suffix = "";

            if (isSmall)
            {
                suffix = "-small";
            }

            return Path.Combine(_folder, $"Dish-{set}-{order}{suffix}.png");
        }
    }
}

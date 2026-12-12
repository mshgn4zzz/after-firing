using AfterFiring.StudioUnity;
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace AfterFiring.Editor.QA
{
    public static class AfterFiringSmokeCapture
    {
        private const int DepthBits = 24;

        public static void Write(Camera camera, string path, int width, int height)
        {
            RenderTexture target = RenderTexture.GetTemporary(width, height, DepthBits, RenderTextureFormat.ARGB32);
            Texture2D image = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture previousTarget = RenderTexture.active;
            RenderTexture previousCameraTarget = camera.targetTexture;
            camera.targetTexture = target;
            StudioSurface surface = Object.FindAnyObjectByType<StudioSurface>();
            surface.RefreshFraming(new Rect(0f, 0f, width, height), new Rect(0f, 0f, width, height));
            Dictionary<Canvas, float> overlays = MoveOverlaysToCamera(camera);

            try
            {
                RenderPipeline.StandardRequest request = new RenderPipeline.StandardRequest();
                request.destination = target;

                if (RenderPipeline.SupportsRenderRequest(camera, request) == false)
                {
                    throw new InvalidOperationException("URP camera capture requires a graphics device.");
                }

                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                Validate(image, path);

                if (Environment.GetEnvironmentVariable("AF_LOSSLESS") == "1")
                {
                    File.WriteAllBytes(path, image.EncodeToPNG());
                }

                File.WriteAllBytes(Path.ChangeExtension(path, ".jpg"), image.EncodeToJPG(90));
            }
            finally
            {
                camera.targetTexture = previousCameraTarget;
                surface.RefreshFraming(camera.pixelRect, Screen.safeArea);
                RestoreOverlays(overlays);
                Canvas.ForceUpdateCanvases();
                RenderTexture.active = previousTarget;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
            }
        }

        private static Dictionary<Canvas, float> MoveOverlaysToCamera(Camera camera)
        {
            Dictionary<Canvas, float> overlays = new Dictionary<Canvas, float>();
            Canvas[] canvases = Object.FindObjectsByType<Canvas>();

            foreach (Canvas canvas in canvases)
            {
                if (canvas.isRootCanvas == false || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                {
                    continue;
                }

                overlays.Add(canvas, canvas.planeDistance);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + 0.1f;
            }

            Canvas.ForceUpdateCanvases();
            return overlays;
        }

        private static void RestoreOverlays(Dictionary<Canvas, float> overlays)
        {
            foreach (KeyValuePair<Canvas, float> overlay in overlays)
            {
                Canvas canvas = overlay.Key;
                canvas.planeDistance = overlay.Value;
                canvas.worldCamera = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
        }

        private static void Validate(Texture2D image, string path)
        {
            Color32[] pixels = image.GetPixels32();
            int visiblePixels = 0;
            int magentaPixels = 0;

            foreach (Color32 pixel in pixels)
            {
                if (pixel.r > 15 || pixel.g > 15 || pixel.b > 15)
                {
                    visiblePixels++;
                }

                if (pixel.r > 175 && pixel.b > 175 && pixel.g < 30)
                {
                    magentaPixels++;
                }
            }

            if (visiblePixels < pixels.Length / 500 || magentaPixels > pixels.Length / 200)
            {
                string filename = Path.GetFileName(path);
                throw new InvalidOperationException($"Invalid URP frame {filename}: " +
                    $"{visiblePixels} visible and {magentaPixels} magenta pixels out of {pixels.Length}.");
            }
        }
    }
}

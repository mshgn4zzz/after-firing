using System;
using AfterFiring.Application;
using AfterFiring.Art;
using AfterFiring.Domain;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AfterFiring.StudioUnity
{
    public class CoatingTextures : IDisposable
    {
        private readonly Material _material;
        private readonly Texture2D[] _layers = new Texture2D[GlazeCanvas.ChannelCount / 3];
        private readonly Texture2D _stencil;
        private readonly byte[] _pixels;
        private readonly Color32[] _guide;
        private readonly Color32[] _colors = new Color32[GlazeCanvas.ChannelCount];
        private readonly int[] _pigments = new int[GlazeCanvas.ChannelCount];
        private readonly int _guideProperty = Shader.PropertyToID("_Guide");
        private readonly int _previewProperty = Shader.PropertyToID("_Preview");

        public CoatingTextures(Material material, int width, int height)
        {
            _material = material;
            _pixels = new byte[width * height * 3];
            _guide = new Color32[width * height];
            _stencil = CreateTexture("Pattern", width, height, TextureFormat.RGBA32, false);

            for (int i = 0; i < _layers.Length; i++)
            {
                _layers[i] = CreateTexture($"Pigment {i}", width, height, TextureFormat.RGB24, true);
            }

            for (int i = 0; i < _pigments.Length; i++)
            {
                _pigments[i] = Shader.PropertyToID($"_Pigment{i}");
            }

            material.SetTexture("_Coating", _layers[0]);
            material.SetTexture("_ExtraCoating", _layers[1]);
            material.SetTexture("_Stencil", _stencil);
        }

        public void SetPattern(StudioFrame frame)
        {
            GlazeOrder order = frame.Order;
            float preview = 0f;
            float guide = 0f;

            if (frame.Phase == StudioPhase.Cover)
            {
                preview = 1f;
            }
            else if (frame.Phase == StudioPhase.Painting && frame.IsGuideVisible)
            {
                guide = 1f;
            }

            _material.SetFloat(_previewProperty, preview);
            _material.SetFloat(_guideProperty, guide);

            for (int channel = 0; channel < _colors.Length; channel++)
            {
                Color32 color = GlazePalette.GetColor(order.GetPigment(channel));
                _material.SetColor(_pigments[channel], color);

                if (frame.Phase == StudioPhase.Painting && channel != frame.GlazeIndex)
                {
                    color.a = 145;
                }

                _colors[channel] = color;
            }

            if (preview == 0f && guide == 0f)
            {
                return;
            }

            for (int y = 0; y < order.Height; y++)
            {
                for (int x = 0; x < order.Width; x++)
                {
                    int target = order.GetTarget(x, y);
                    Color32 tint = default;

                    if (target != GlazeOrder.Bare)
                    {
                        tint = _colors[target];
                    }

                    _guide[y * order.Width + x] = tint;
                }
            }

            _stencil.SetPixels32(_guide);
            _stencil.Apply(false);
        }

        public void Upload(GlazeCanvas coating)
        {
            for (int i = 0; i < _layers.Length; i++)
            {
                coating.CopyPacked(_pixels, i);
                _layers[i].LoadRawTextureData(_pixels);
                _layers[i].Apply(false);
            }
        }

        public void Dispose()
        {
            foreach (Texture2D texture in _layers)
            {
                Object.Destroy(texture);
            }

            Object.Destroy(_stencil);
        }

        private static Texture2D CreateTexture(string name, int width, int height, TextureFormat format, bool isLinear)
        {
            return new Texture2D(width, height, format, false, isLinear)
            {
                name = name,
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }
    }
}

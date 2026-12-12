using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public class GlazeChip : MaskableGraphic
    {
        private const float ApproachSpeed = 15f;
        private const float AtlasWidth = 512f;
        private const float AtlasHeight = 256f;
        private const float SampleSize = 80f;

        private Texture2D _atlas;
        private RectTransform _sample;
        private Rect _region;
        private float _selected;
        private float _displaySelected;

        public override Texture mainTexture
        {
            get
            {
                if (_atlas != null)
                {
                    return _atlas;
                }

                return base.mainTexture;
            }
        }

        private void Update()
        {
            if (Mathf.Abs(_selected - _displaySelected) < 0.002f)
            {
                return;
            }

            _displaySelected = Mathf.Lerp(
                _displaySelected, _selected, 1f - Mathf.Exp(-Time.deltaTime * ApproachSpeed));
            MoveSample();
            SetVerticesDirty();
        }

        public static Rect GetRegion(Rect source)
        {
            return new Rect(source.x / AtlasWidth, 1f - source.yMax / AtlasHeight, source.width / AtlasWidth,
                source.height / AtlasHeight);
        }

        public void SetUp(Texture2D atlas, RectTransform sample, int glaze)
        {
            _atlas = atlas;
            _sample = sample;
            MoveSample();
            _region = GetRegion(new Rect(glaze * SampleSize, 0f, SampleSize, SampleSize));
            SetMaterialDirty();
            SetVerticesDirty();
        }

        public void SetSelected(bool isSelected)
        {
            _selected = 0f;

            if (isSelected)
            {
                _selected = 1f;
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            float radius = Mathf.Min(area.width, area.height) * Mathf.Lerp(0.46f, 0.48f, _displaySelected);
            Vector2 center = area.center;
            Color tint = color;
            mesh.AddVert(center + new Vector2(-radius, -radius), tint, new Vector2(_region.xMin, _region.yMin));
            mesh.AddVert(center + new Vector2(-radius, radius), tint, new Vector2(_region.xMin, _region.yMax));
            mesh.AddVert(center + new Vector2(radius, radius), tint, new Vector2(_region.xMax, _region.yMax));
            mesh.AddVert(center + new Vector2(radius, -radius), tint, new Vector2(_region.xMax, _region.yMin));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }

        private void MoveSample()
        {
            _sample.anchoredPosition = new Vector2(0f, 10f * _displaySelected);
        }
    }
}

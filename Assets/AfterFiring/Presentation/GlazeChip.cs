using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public class GlazeChip : MaskableGraphic
    {
        private const float ApproachSpeed = 15f;
        private const float CellInset = 0.036f;

        private Texture2D _atlas;
        private EnamelPlate _selection;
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
            _selection.color = new Color(1f, 1f, 1f, _displaySelected);
            SetVerticesDirty();
        }

        public void SetUp(Texture2D atlas, EnamelPlate selection, int glaze)
        {
            _atlas = atlas;
            _selection = selection;
            _selection.color = new Color(1f, 1f, 1f, 0f);
            float x = 0.5f * (glaze % 2);
            float y = 0.5f * (1 - glaze / 2);
            _region = new Rect(x + CellInset, y + CellInset, 0.5f - 2f * CellInset, 0.5f - 2f * CellInset);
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
            float radius = Mathf.Min(area.width, area.height) * Mathf.Lerp(0.47f, 0.52f, _displaySelected);
            Vector2 center = area.center;
            Color tint = Color.Lerp(new Color(0.93f, 0.91f, 0.92f, 1f), Color.white, _displaySelected);
            mesh.AddVert(center + new Vector2(-radius, -radius), tint, new Vector2(_region.xMin, _region.yMin));
            mesh.AddVert(center + new Vector2(-radius, radius), tint, new Vector2(_region.xMin, _region.yMax));
            mesh.AddVert(center + new Vector2(radius, radius), tint, new Vector2(_region.xMax, _region.yMax));
            mesh.AddVert(center + new Vector2(radius, -radius), tint, new Vector2(_region.xMax, _region.yMin));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }
    }
}

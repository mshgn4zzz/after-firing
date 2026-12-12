using System;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public class StudioMarks
    {
        private const float PageSize = 128f;

        public readonly Rect Stencil = new Rect(0, 0, 32, 32);
        public readonly Rect Brush = new Rect(32, 0, 32, 32);
        public readonly Rect Sponge = new Rect(64, 0, 32, 32);
        public readonly Rect Liner = new Rect(96, 0, 32, 32);
        public readonly Rect Undo = new Rect(0, 32, 32, 32);
        public readonly Rect Wash = new Rect(32, 32, 32, 32);
        public readonly Rect Eye = new Rect(64, 32, 32, 32);
        public readonly Rect Pause = new Rect(96, 32, 32, 32);
        public readonly Rect Bag = new Rect(0, 64, 32, 32);
        public readonly Rect Next = new Rect(32, 64, 32, 32);
        public readonly Rect Check = new Rect(64, 64, 32, 32);
        public readonly Rect Flame = new Rect(96, 64, 32, 32);
        public readonly Rect Kiln = new Rect(0, 96, 32, 32);
        public readonly Rect Store = new Rect(32, 96, 32, 32);

        public readonly Rect Fill = new Rect(64, 96, 32, 32);
        public readonly Rect Flower = new Rect(96, 96, 32, 32);

        private readonly Texture2D _art;

        public StudioMarks()
        {
            _art = Resources.Load<Texture2D>("Textures/UI/Marks");

            if (_art == null)
            {
                throw new InvalidOperationException("The workshop needs the tool illustrations.");
            }
        }

        public static Rect GetRegion(Rect region)
        {
            return new Rect(region.x / PageSize, 1f - region.yMax / PageSize,
                region.width / PageSize, region.height / PageSize);
        }

        public RawImage Print(RectTransform target, Rect region)
        {
            RawImage image = target.gameObject.AddComponent<RawImage>();
            image.texture = _art;
            image.uvRect = GetRegion(region);
            image.raycastTarget = false;
            return image;
        }
    }
}

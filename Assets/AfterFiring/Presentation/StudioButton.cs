using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public class StudioButton
    {
        private readonly StudioControl _control;
        private readonly CanvasGroup _group;
        private readonly Graphic _face;

        public StudioButton(StudioControl control, Graphic face, Text label)
        {
            _control = control;
            _face = face;
            Label = label;
            _group = control.gameObject.AddComponent<CanvasGroup>();
        }

        public Text Label { get; }

        public void SetAction(StudioCommand command, float value = 0f)
        {
            _control.SetAction(command, value);
        }

        public void SetTop(float y)
        {
            RectTransform rect = (RectTransform)_control.transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -y);
        }

        public void SetBounds(float x, float y, float width, float height)
        {
            RectTransform rect = (RectTransform)_control.transform;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            Label.rectTransform.sizeDelta = new Vector2(width - 16f, height);
        }

        public void SetVisible(bool isVisible)
        {
            _control.gameObject.SetActive(isVisible);
        }

        public void SetAvailable(bool isAvailable, float disabledOpacity = 0.56f)
        {
            _control.SetAvailable(isAvailable);
            _group.alpha = 1f;

            if (isAvailable == false)
            {
                _group.alpha = disabledOpacity;
            }
        }

        public void SetColors(Color background, Color ink)
        {
            _face.color = background;
            Label.color = ink;
        }
    }
}

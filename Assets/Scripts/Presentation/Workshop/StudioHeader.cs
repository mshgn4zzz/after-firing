using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public class StudioHeader : MonoBehaviour
    {
        [SerializeField] private RawImage _rim;
        [SerializeField] private Text _balance;
        [SerializeField] private StudioControl _shop;
        [SerializeField] private CanvasGroup _shopGroup;
        [SerializeField] private StudioControl _pause;

        private readonly Rect _coverLip = new Rect(0f, 198f, 512f, 58f);
        private readonly Rect _workshopLip = new Rect(344f, 134f, 160f, 54f);

        public StudioControl Shop => _shop;
        public StudioControl Pause => _pause;

        public void SetUp(RawImage rim, Text balance, StudioControl shop, StudioControl pause)
        {
            _rim = rim;
            _balance = balance;
            _shop = shop;
            _pause = pause;
            _shopGroup = shop.GetComponent<CanvasGroup>();
        }

        public void Render(StudioFrame frame, bool isVisible)
        {
            _rim.gameObject.SetActive(isVisible);
            _balance.text = StudioCopy.FormatCompactCoins(frame.Profile.Balance);
            _shop.SetAvailable(frame.Phase != StudioPhase.Firing);
            _shopGroup.alpha = 1f;

            if (frame.Phase == StudioPhase.Firing)
            {
                _shopGroup.alpha = 0.56f;
            }

            var header = (RectTransform)transform;
            header.anchoredPosition = new Vector2(0f, -8f);
            _rim.rectTransform.sizeDelta = new Vector2(0f, 72f);
            _rim.uvRect = GlazeChip.GetRegion(_workshopLip);

            if (frame.Phase == StudioPhase.Cover)
            {
                header.anchoredPosition = new Vector2(0f, -34f);
                _rim.rectTransform.sizeDelta = new Vector2(0f, 96f);
                _rim.uvRect = GlazeChip.GetRegion(_coverLip);
            }
        }
    }
}

using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public class ShopListing : MonoBehaviour
    {
        [SerializeField] private Upgrade _item;
        [SerializeField] private RawImage _icon;
        [SerializeField] private Text _title;
        [SerializeField] private Text _level;
        [SerializeField] private Text _benefit;
        [SerializeField] private Text _price;
        [SerializeField] private RawImage _coin;
        [SerializeField] private RawImage _glaze;
        [SerializeField] private StudioControl _purchase;
        [SerializeField] private Color _available = new Color32(31, 90, 101, 255);
        [SerializeField] private Color _unaffordable = new Color32(166, 68, 43, 255);
        [SerializeField] private Color _complete = new Color32(78, 91, 94, 255);

        public Upgrade Item => _item;

        public void SetUp(RawImage icon, Text title, Text level, Text benefit, Text price, RawImage coin,
            RawImage glaze, StudioControl purchase)
        {
            _icon = icon;
            _title = title;
            _level = level;
            _benefit = benefit;
            _price = price;
            _coin = coin;
            _glaze = glaze;
            _purchase = purchase;
        }

        public void SetItem(Upgrade item, Rect icon)
        {
            _item = item;
            _icon.uvRect = StudioMarks.GetRegion(icon);
            _purchase.name = $"Upgrade {(int)item}";
            _purchase.SetAction(StudioCommand.Purchase, (int)item);
        }

        public void Render(StudioProfile profile, StudioCopy copy)
        {
            int level = profile.GetLevel(_item);
            int price = UpgradeShop.GetPrice(_item, level);
            bool isAffordable = price > 0 && profile.Balance >= price;
            _title.text = copy.GetUpgrade(_item);
            _level.text = $"{level}/{UpgradeShop.MaxLevel}";
            _benefit.text = copy.GetBenefit(_item, level);
            _purchase.SetAvailable(isAffordable);
            _coin.gameObject.SetActive(price > 0);
            _glaze.color = _available;

            if (price == 0)
            {
                _glaze.color = _complete;
                StudioLayout.Position(_price.rectTransform, 4f, 0f, 180f, 78f);
                _price.text = copy.Pick("Макс.", "Max");
                return;
            }

            if (isAffordable == false)
            {
                _glaze.color = _unaffordable;
            }

            StudioLayout.Position(_price.rectTransform, 21f, 0f, 89f, 78f);
            _price.text = StudioCopy.FormatCoins(price);
        }
    }
}

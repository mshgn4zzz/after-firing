using System;
using System.Collections.Generic;
using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public class ShopView : MenuScreen
    {
        [SerializeField] private Text _title;
        [SerializeField] private Text _wallet;
        [SerializeField] private Text _close;
        [SerializeField] private Text _sets;
        [SerializeField] private RectTransform _closeAction;
        [SerializeField] private StudioControl _setsAction;
        [SerializeField] private ShopListing[] _listings;

        protected override void Awake()
        {
            base.Awake();

            if (_listings == null || _listings.Length != UpgradeShop.UpgradeCount)
            {
                throw new InvalidOperationException("Each upgrade requires one shop listing.");
            }

            var items = new HashSet<Upgrade>();

            foreach (ShopListing listing in _listings)
            {
                if (listing == null || (uint)listing.Item >= UpgradeShop.UpgradeCount ||
                    items.Add(listing.Item) == false)
                {
                    throw new InvalidOperationException("Missing, invalid or duplicate upgrade.");
                }
            }
        }

        public void SetUp(Text title, Text wallet, Text close, Text sets, ShopListing[] listings)
        {
            _title = title;
            _wallet = wallet;
            _close = close;
            _sets = sets;
            _closeAction = (RectTransform)close.GetComponentInParent<StudioControl>().transform;
            _setsAction = sets.GetComponentInParent<StudioControl>();
            _listings = listings;
        }

        protected override bool IsVisible(StudioFrame frame)
        {
            return frame.Panel == StudioPanel.Shop;
        }

        protected override void RenderContent(StudioFrame frame)
        {
            _title.text = Copy.Pick("Улучшения", "Upgrades");
            _wallet.text = StudioCopy.FormatCoins(frame.Profile.Balance);
            _close.text = Copy.Pick("Закрыть", "Close");
            _sets.text = Copy.Pick("Сервизы", "Dish sets");
            bool isCover = frame.Phase == StudioPhase.Cover;
            _setsAction.gameObject.SetActive(isCover);
            _closeAction.anchorMin = Vector2.zero;

            if (isCover)
            {
                _closeAction.anchorMin = new Vector2(0.5f, 0f);
            }

            foreach (ShopListing listing in _listings)
            {
                listing.Render(frame.Profile, Copy);
            }
        }
    }
}

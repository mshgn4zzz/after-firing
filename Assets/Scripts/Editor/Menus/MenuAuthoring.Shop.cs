using AfterFiring.Application;
using AfterFiring.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static AfterFiring.Presentation.StudioLayout;

namespace AfterFiring.Editor
{
    public partial class MenuAuthoring
    {
        private const string ListingPath = "Assets/Resources/Prefabs/UI/ShopListing.prefab";
        private const float RowHeight = 130f;
        private const float ListTop = 108f;

        public void CreateShop()
        {
            RectTransform root = CreateCanvas("Shop", 40);
            RectTransform blocker = CreateNode("Block input", root);
            Stretch(blocker);
            Paint(blocker, new Color32(9, 25, 40, 190), true);
            RectTransform safe = CreateNode("Safe area", root);
            Stretch(safe);
            RectTransform page = CreateNode("Portrait shop", safe);
            page.sizeDelta = new Vector2(PageWidth, PageHeight);
            RectTransform panel = CreateNode("Upgrade shop", page);
            float bottom = ListTop + RowHeight * UpgradeShop.UpgradeCount;
            panel.sizeDelta = new Vector2(672f, bottom + 98f);
            GlazePlate(panel, _paper, 24f).raycastTarget = true;
            Text title = AddText(panel, "Title", "Улучшения", _heading, 48, _ink, 32, 18, 384, 86);
            title.alignment = TextAnchor.MiddleLeft;
            Text wallet = AddText(panel, "Balance", "0", _bold, 29, _accent, 384, 18, 208, 78);
            wallet.alignment = TextAnchor.MiddleRight;
            wallet.resizeTextMinSize = 14;
            AddCoin(panel, 602, 36, 42);

            GameObject prefab = GetListingPrefab();
            var listings = new ShopListing[UpgradeShop.UpgradeCount];
            Rect[] icons =
            {
                _marks.Stencil, _marks.Kiln, _marks.Store, _marks.Fill, _marks.Undo, _marks.Sponge, _marks.Flower
            };

            for (int i = 0; i < listings.Length; i++)
            {
                var item = (Upgrade)i;
                var row = (GameObject)PrefabUtility.InstantiatePrefab(prefab, panel);
                row.name = item.ToString();
                Position((RectTransform)row.transform, 0, ListTop + i * RowHeight, 672, RowHeight);
                ShopListing listing = row.GetComponent<ShopListing>();
                listing.SetItem(item, icons[i]);
                listing.Render(new StudioProfile(true), _copy);
                listings[i] = listing;

                foreach (Component component in row.GetComponentsInChildren<Component>(true))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject);
                }
            }

            RectTransform footer = CreateNode("Navigation", panel);
            Position(footer, 32, bottom, 608, 92);
            AddRule("Bottom rule", footer, 0, 0, 608, 1, _line);
            RectTransform sets = AddAction(footer, "Dish sets", StudioCommand.Album, 0, 0, 304, 92);
            Text album = AddText(sets, "Label", "Сервизы", _bold, 25, _accent, 0, 0, 304, 92);
            RectTransform close = AddAction(footer, "Close shop", StudioCommand.Back, 304, 0, 304, 92);
            Stretch((RectTransform)close.parent);
            ((RectTransform)close.parent).anchorMin = new Vector2(0.5f, 0f);
            Text back = AddText(close, "Label", "Закрыть", _bold, 25, _accent, 0, 0, 304, 92);
            Stretch(back.rectTransform);
            ShopView shop = root.gameObject.AddComponent<ShopView>();
            shop.SetUp(title, wallet, back, album, listings);
            shop.SetLayout(safe, page);
        }

        private GameObject GetListingPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ListingPath);

            if (prefab != null)
            {
                return prefab;
            }

            if (AssetDatabase.IsValidFolder("Assets/Resources/Prefabs") == false)
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Prefabs");
            }

            if (AssetDatabase.IsValidFolder("Assets/Resources/Prefabs/UI") == false)
            {
                AssetDatabase.CreateFolder("Assets/Resources/Prefabs", "UI");
            }

            RectTransform row = CreateNode("ShopListing", null);
            Position(row, 0, 0, 672, RowHeight);
            AddRule("Row rule", row, 32, 0, 608, 1, _line);
            RawImage icon = AddMark(row, _marks.Stencil, 34, 38, 54, _accent);
            Text title = AddText(row, "Upgrade", "", _body, 25, _ink, 108, 21, 256, 42);
            title.alignment = TextAnchor.MiddleLeft;
            Text level = AddText(row, "Level", "", _body, 21, _secondary, 364, 21, 76, 42);
            level.alignment = TextAnchor.MiddleRight;
            Text benefit = AddText(row, "Benefit", "", _body, 21, _secondary, 108, 67, 344, 38);
            benefit.alignment = TextAnchor.MiddleLeft;
            RectTransform buy = AddAction(row, "Upgrade 0", StudioCommand.Purchase, 456, 21, 188, 92);
            RawImage face = AddGlaze(buy, new Rect(0, 82, 336, 114), _accent);
            Text price = AddText(buy, "Price", "", _bold, 26, _paper, 21, 0, 89, 78);
            RawImage coin = AddCoin(buy, 110, 23, 34);
            ShopListing listing = row.gameObject.AddComponent<ShopListing>();
            listing.SetUp(icon, title, level, benefit, price, coin, face, buy.parent.GetComponent<StudioControl>());
            listing.Render(new StudioProfile(true), _copy);
            prefab = PrefabUtility.SaveAsPrefabAsset(row.gameObject, ListingPath);
            Object.DestroyImmediate(row.gameObject);
            return prefab;
        }

        private RawImage AddCoin(RectTransform parent, float x, float y, float size)
        {
            RectTransform coin = CreateNode("Glaze coin", parent);
            Position(coin, x, y, size, size);
            RawImage image = coin.gameObject.AddComponent<RawImage>();
            image.texture = _coin;
            image.raycastTarget = false;
            return image;
        }
    }
}

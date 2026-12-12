using AfterFiring.Application;
using UnityEngine;
using UnityEngine.UI;
using static AfterFiring.Presentation.StudioLayout;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
        private readonly StudioButton[] _shelf = new StudioButton[SetCatalogue.PerCollection];
        private readonly RawImage[] _portraits = new RawImage[SetCatalogue.PerCollection];
        private readonly Text[] _counts = new Text[SetCatalogue.PerCollection];

        private RectTransform _album;
        private RectTransform _shelves;
        private RectTransform _detail;
        private RectTransform _collectionHeader;
        private RectTransform _pageControls;
        private Text _pageTitle;
        private Text _pageNumber;
        private Text _pageProgress;
        private Text _pieceNumber;
        private Text _plan;
        private Text _detailTitle;
        private RawImage _selectedDish;
        private StudioButton _closeAlbum;
        private StudioButton _previousDish;
        private StudioButton _followingDish;
        private StudioButton _playDish;
        private StudioButton _replayDish;
        private int _albumPage = -1;
        private int _activeSet = -1;
        private int _albumOrder;

        private void BuildAlbum()
        {
            RectTransform panel = BuildPaperWindow("Set album", 1152f);
            _album = (RectTransform)panel.parent;
            _collectionHeader = CreateNode("Collection header", panel);
            Position(_collectionHeader, 0f, 0f, 672f, 160f);
            _closeAlbum = AddAction(_collectionHeader, "Close album", StudioCommand.Back, 22f, 5f, 189f, 83f);
            AddButtonMark(_closeAlbum, _atlas.Undo, 11f, 32f, _accent);
            _closeAlbum.SetColors(Color.clear, _accent);
            _pageProgress = AddText("Orders completed", _collectionHeader, "", 323f, 5f, 317f, 83f, 23, _secondary);
            _pageProgress.alignment = TextAnchor.MiddleRight;
            _pageTitle = AddDisplay("Collection title", _collectionHeader, "", 28f, 71f, 616f, 91f, 48);
            _pageTitle.alignment = TextAnchor.MiddleCenter;
            _shelves = CreateNode("Eight sets", panel);
            Position(_shelves, 16f, 179f, 640f, 860f);

            for (int i = 0; i < _shelf.Length; i++)
            {
                BuildSetSlot(i);
            }

            _pageControls = CreateNode("Page controls", panel);
            Position(_pageControls, 0f, 1047f, 672f, 95f);
            AddRule("Bottom rule", _pageControls, 32f, 0f, 608f, 1f, _line);
            AddPageArrow(_pageControls, "Previous page", StudioCommand.Page, 73f, 0f, -1);
            AddPageArrow(_pageControls, "Next page", StudioCommand.Page, 483f, 0f, 1);
            _pageNumber = AddText("Collection number", _pageControls, "", 194f, 0f, 284f, 94f, 26, _ink);
            _pageNumber.alignment = TextAnchor.MiddleCenter;
            BuildDetail(panel);
            _album.gameObject.SetActive(false);
        }

        private void BuildSetSlot(int index)
        {
            float x = index % 2 * 320f;
            StudioButton slot = AddAction(_shelves, $"Set {index}", StudioCommand.OpenSet,
                x, 215f * (index / 2), 320f, 210f, false, index);
            _shelf[index] = slot;
            slot.SetColors(Color.clear, _ink);
            RectTransform root = (RectTransform)slot.Label.transform.parent;
            _portraits[index] = AddPicture(root, "Dish", null);
            Position(_portraits[index].rectTransform, 95f, 0f, 130f, 130f);
            Position(slot.Label.rectTransform, 4f, 131f, 312f, 41f);
            _counts[index] = AddText("Pieces", root, "", 8f, 166f, 304f, 34f, 20, _secondary);
            _counts[index].alignment = TextAnchor.MiddleCenter;
        }

        private void BuildDetail(RectTransform panel)
        {
            _detail = CreateNode("Set detail", panel);
            Stretch(_detail);
            _detailTitle = AddDisplay("Album title", _detail, "", 24f, 74f, 624f, 97f, 51);
            _detailTitle.alignment = TextAnchor.MiddleCenter;
            _selectedDish = AddPicture(_detail, "Saved work", null);
            Position(_selectedDish.rectTransform, 66f, 184f, 540f, 540f);
            _previousDish = AddPageArrow(_detail, "Previous piece", StudioCommand.BrowseDish, 64f, 735f, -1);
            _followingDish = AddPageArrow(_detail, "Following piece", StudioCommand.BrowseDish, 492f, 735f, 1);
            _pieceNumber = AddText("Piece number", _detail, "", 176f, 735f, 320f, 94f, 24, _accent);
            _pieceNumber.alignment = TextAnchor.MiddleCenter;
            _plan = AddText("Techniques", _detail, "", 22f, 829f, 628f, 74f, 24, _secondary);
            _plan.alignment = TextAnchor.MiddleCenter;
            _playDish = AddAction(_detail, "Play set", StudioCommand.PlaySet, 144f, 918f, 384f, 119f, true);
            _replayDish = AddAction(_detail, "Replay piece", StudioCommand.PlaySet, 137f, 1031f, 398f, 94f);
            _replayDish.SetColors(Color.clear, _accent);
        }

        private StudioButton AddPageArrow(RectTransform parent, string name, StudioCommand command,
            float x, float y, int direction)
        {
            StudioButton action = AddAction(parent, name, command, x, y, 116f, 94f, false, direction);
            RectTransform face = (RectTransform)action.Label.transform.parent;
            RawImage arrow = AddPrint(face, "Direction", _atlas.Next, 37f, 25f, 44f, 44f);
            arrow.color = _accent;
            CenterGraphic(arrow.rectTransform, 59f, 47f);
            arrow.rectTransform.localScale = new Vector3(direction, 1f, 1f);
            return action;
        }

        private void RenderAlbum(StudioFrame frame)
        {
            bool isDetail = frame.SelectedSet >= 0;
            _closeAlbum.Label.text = _copy.Pick("Назад", "Back");
            _shelves.gameObject.SetActive(isDetail == false);
            _pageTitle.gameObject.SetActive(isDetail == false);
            _detail.gameObject.SetActive(isDetail);
            _pageControls.gameObject.SetActive(isDetail == false);
            _pageProgress.text = _copy.GetAlbumPage(frame);

            if (isDetail)
            {
                if (_activeSet != frame.SelectedSet)
                {
                    _activeSet = frame.SelectedSet;
                    _albumOrder = Mathf.Max(0, frame.Profile.CompletedDishes[_activeSet] - 1);
                }

                BrowseDish(frame, 0);
                return;
            }

            _activeSet = -1;

            if (_albumPage != frame.AlbumPage)
            {
                _archive.ClearPreviews();
            }

            _albumPage = frame.AlbumPage;
            _pageTitle.text = _copy.GetCollection(_albumPage);
            int page = _albumPage + 1;
            _pageNumber.text = $"{page} / {SetCatalogue.Collections}";

            for (int index = 0; index < _shelf.Length; index++)
            {
                int set = _albumPage * SetCatalogue.PerCollection + index;
                int count = frame.Profile.CompletedDishes[set];
                _shelf[index].Label.text = _copy.GetSet(set);
                _portraits[index].texture = _archive.GetThumbnail(set, count, _printer);
                string progress = $"{count} / {frame.Catalogue.GetCount(set)}";

                if (index >= SetCatalogue.MainSets)
                {
                    progress = _copy.Pick("Бонус  ·  ", "Bonus  ·  ") + progress;
                }

                _counts[index].text = progress;
            }
        }

        private void BrowseDish(StudioFrame frame, int delta)
        {
            int set = frame.SelectedSet;
            int count = frame.Profile.CompletedDishes[set];
            int total = frame.Catalogue.GetCount(set);
            _albumOrder = Mathf.Clamp(_albumOrder + delta, 0, Mathf.Max(0, count - 1));
            _detailTitle.text = _copy.GetSet(set);
            _previousDish.SetVisible(_albumOrder > 0);
            _followingDish.SetVisible(_albumOrder < count - 1);
            _selectedDish.texture = _archive.GetPreview(set, _albumOrder, _printer);
            _pieceNumber.text = _copy.Pick("Образец", "Sample");
            _replayDish.SetVisible(count > 0 && count < total);

            if (count > 0)
            {
                int number = _albumOrder + 1;
                _pieceNumber.text = _copy.Pick($"Заказ {number} из {total}", $"Order {number} of {total}");
                _replayDish.Label.text = _copy.Pick("Повторить этот", "Replay this order");
                _replayDish.SetAction(StudioCommand.PlaySet, _albumOrder);
            }

            int order = count;

            if (count == total)
            {
                order = _albumOrder;
                _playDish.Label.text = _copy.Pick("Повторить", "Replay");
            }
            else
            {
                int next = count + 1;
                _playDish.Label.text = _copy.Pick($"К заказу {next}", $"Play order {next}");
            }

            _playDish.SetAction(StudioCommand.PlaySet, order);
            int steps = frame.Catalogue.GetTask(set, order).Count;
            string description = _copy.GetTechnique(frame.Catalogue.GetTask(set, order).First);

            for (int step = 1; step < steps; step++)
            {
                description += "  ·  " + _copy.GetTechnique(frame.Catalogue.GetTask(set, order).GetStep(step));
            }

            _plan.text = description;
        }
    }
}

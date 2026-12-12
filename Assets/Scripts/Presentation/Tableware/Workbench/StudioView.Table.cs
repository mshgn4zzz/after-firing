using AfterFiring.Application;
using AfterFiring.Domain;
using UnityEngine;
using static AfterFiring.Presentation.StudioLayout;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
        private DishPiece _displayedPiece;
        private TableSession _archivedTable;
        private int _displayedCount = -1;
        private int _displayedInk = -1;
        private int _displayedMeter = -1;
        private int _displayedSpeed = -1;
        private DishMotion _displayedMotion;
        private ResistStage _displayedStage;
        private bool _isOpen;
        private bool _isPhotoSaved;
        private bool _isArtworkStored;
        private bool _isWorking;
        private bool _isDone;
        private bool _isReadyToFire;
        private bool _isAligned;

        private void RenderTable(StudioFrame frame, bool isNewPhase)
        {
            if (_tableRoot == null)
            {
                BuildTable();
            }

            _tableRoot.gameObject.SetActive(true);
            bool isAlbum = frame.Phase == StudioPhase.Album;
            _tableWork.gameObject.SetActive(isAlbum == false && frame.IsPaused == false);
            _album.gameObject.SetActive(isAlbum);

            if (isAlbum)
            {
                _zoom.gameObject.SetActive(false);
                RenderAlbum(frame);
                return;
            }

            if (isNewPhase)
            {
                _archive.ClearPreviews();
                _albumPage = -1;
            }

            TableSession table = frame.Table;
            DishPiece piece = table.Piece;
            bool isNewPiece = piece != _displayedPiece;
            bool isChanged = isNewPiece || isNewPhase || _isOpen != table.IsSampleOpen || _isDone != piece.IsComplete;
            _isOpen = table.IsSampleOpen;
            _zoom.gameObject.SetActive(_isOpen);
            _tableGuide.SetPiece(piece, _tablePalette, table.Set / SetCatalogue.PerCollection,
                frame.IsPaused || _isOpen);
            _contact.gameObject.SetActive(frame.IsPaused == false && _isOpen == false &&
                piece.IsComplete == false && piece.Motion == DishMotion.None);

            if (_isOpen || frame.IsPaused)
            {
                return;
            }

            if (isNewPiece)
            {
                _displayedPiece = piece;
                _displayedMeter = -1;
                _isPhotoSaved = false;
                Angle = 0f;
                _tableDish.localRotation = Quaternion.identity;
            }

            _printer.Render(table);

            if (piece.IsComplete && _archivedTable != table)
            {
                _archivedTable = table;
                _isArtworkStored = _archive.Store(table, _printer.Image);
            }

            if (isChanged)
            {
                FitTable();
            }

            UpdateDishArt(table);
            UpdateDishMeter(table, isChanged);
        }

        private void UpdateDishArt(TableSession table)
        {
            DishPiece piece = table.Piece;
            _filmTab.gameObject.SetActive(piece.Film == ResistStage.Peel && piece.Peel < 0.84f);

            if (piece.Film == ResistStage.Peel)
            {
                float edge = 0.8f - 1.86f * piece.Peel;
                _filmTab.rectTransform.anchoredPosition = new Vector2(edge * _tableDish.rect.width * 0.5f, 0f);
            }

            int percent = Mathf.RoundToInt(table.Spin01 * 100f);

            if (_displayedSpeed != percent)
            {
                _displayedSpeed = percent;
                _dishDial.SetLevel(table.Spin01);
                _dishSpeed.text = $"{percent}%";
            }
        }

        private void UpdateDishMeter(TableSession table, bool isChanged)
        {
            DishPiece piece = table.Piece;
            int value = piece.Count;

            if (piece.Technique == DishTechnique.Marble)
            {
                value = piece.Wet.Count;
            }
            else if (piece.Technique == DishTechnique.Resist)
            {
                value = (int)(piece.Mask.GetCoverage() * 100f / BrushMask.Target);
                value += (int)piece.Film * 150;
            }

            bool isReady = piece.IsReady();
            bool isAligned = piece.Technique == DishTechnique.Align && piece.IsAligned();

            if (isChanged || _displayedInk != piece.Ink || _displayedCount != piece.Count ||
                _displayedMotion != piece.Motion || _displayedStage != piece.Film || _isWorking != piece.IsHeld ||
                _isReadyToFire != isReady || _isAligned != isAligned ||
                (_displayedMeter == 0 && value > 0) || (_displayedMeter < 100 && value >= 100))
            {
                _displayedCount = piece.Count;
                _displayedInk = piece.Ink;
                _displayedMotion = piece.Motion;
                _displayedStage = piece.Film;
                _isDone = piece.IsComplete;
                _isWorking = piece.IsHeld;
                _isReadyToFire = isReady;
                _isAligned = isAligned;
                UpdateDishText(_frame);
            }

            if (value != _displayedMeter || isChanged)
            {
                _displayedMeter = value;
                _tableMeter.text = _copy.GetCounter(piece);
            }
        }

        private void UpdateDishText(StudioFrame frame)
        {
            TableSession table = frame.Table;
            DishPiece piece = table.Piece;
            bool isDone = piece.IsComplete;
            bool isPaint = piece.UsesPalette();
            bool isAssist = piece.Film == ResistStage.Peel || piece.Technique == DishTechnique.Align;
            bool isBusy = piece.Motion != DishMotion.None || piece.IsHeld;
            _tableTitle.text = _copy.GetSet(table.Set);
            _tableStage.text = _copy.GetStage(table);
            _tablePrompt.text = _copy.GetDishPrompt(table);
            _tableAlbum.Label.text = _copy.Pick("Альбом", "Album");
            _sampleTitle.text = _copy.Pick("Образец", "Sample");
            _inspect.Label.text = _sampleTitle.text;
            _sampleClose.text = _copy.Pick("Закрыть", "Close");
            _dishSpeedName.text = _copy.Pick("Скорость", "Speed");
            _inspect.SetVisible(isDone == false);
            _fee.gameObject.SetActive(isDone && frame.Reward > 0);
            _feeCoin.gameObject.SetActive(isDone && frame.Reward > 0);
            _retryDish.SetVisible(isDone);
            _export.SetVisible(isDone);
            _tableUndo.SetVisible(isDone == false);
            _tableUndo.SetAvailable(table.IsUndoAvailable && isBusy == false);
            _tableUndo.Label.text = _copy.Pick("Отмена", "Undo");

            if (piece.Film != ResistStage.Paint)
            {
                _tableUndo.Label.text = _copy.Pick("Смыть", "Wash");
            }
            else if (table.Step > 0 && piece.Count == 0 && piece.IsStamped == false &&
                (piece.Wet == null || piece.Wet.Count == 0) && piece.Mask == null)
            {
                _tableUndo.Label.text = _copy.Pick("Назад", "Back");
            }

            bool isAvailable = (isDone || isAssist || piece.IsReady()) && isBusy == false;
            _advanceDish.SetAvailable(isAvailable, 0.72f);
            _advanceDish.SetColors(_clay, _ink);

            if (isAvailable == false)
            {
                _advanceDish.SetColors(new Color32(231, 211, 183, 255), _ink);
            }

            _wellRack.gameObject.SetActive(isPaint && isDone == false);
            bool isMotor = piece.CanRotate();
            _dishMotor.gameObject.SetActive(isMotor);
            Position(_tableMeter.rectTransform, 371f, 49f, 129f, 76f);
            Position(_wellRack, 35f, 38f, 348f, 135f);

            if (isPaint == false)
            {
                Position(_tableMeter.rectTransform, 200f, 49f, 320f, 76f);
            }
            else if (isMotor == false)
            {
                Position(_wellRack, 114f, 38f, 348f, 135f);
                Position(_tableMeter.rectTransform, 464f, 49f, 143f, 76f);
            }

            if (isDone)
            {
                _retryDish.Label.text = _copy.Pick("Заново", "Retry");
                _export.Label.text = _copy.Pick("Сохранить фото", "Save photo");
                _export.SetAvailable(_isPhotoSaved == false);

                if (_isPhotoSaved)
                {
                    _export.Label.text = _copy.Pick("Сохранено", "Photo saved");
                }

                if (_isArtworkStored == false)
                {
                    _tablePrompt.text = _copy.Pick("Не удалось сохранить снимок", "Could not save the photo");
                }

                _fee.text = "+" + StudioCopy.FormatCoins(frame.Reward);
                _advanceDish.Label.text = _copy.Pick("Ещё заказ", "Next order");
                if (frame.IsMixedOrder)
                {
                    _advanceDish.Label.text = _copy.Pick("К кругу", "Back to wheel");
                }

                _advanceDish.SetAction(StudioCommand.Next);
            }
            else if (isAssist)
            {
                _advanceDish.Label.text = _copy.Pick("Подсказка", "Hint");

                if (piece.Film == ResistStage.Peel)
                {
                    _advanceDish.Label.text = _copy.Pick("Снять плёнку", "Peel off");
                }

                _advanceDish.SetAction(StudioCommand.AssistDish);
            }
            else
            {
                _advanceDish.Label.text = _copy.GetDishAction(table);
                _advanceDish.SetAction(StudioCommand.AdvanceDish);
            }

            if (isPaint)
            {
                int collection = table.Set / SetCatalogue.PerCollection;

                for (int i = 0; i < _wells.Length; i++)
                {
                    _wells[i].color = _tablePalette.GetColor(piece.Technique, collection, i);
                    _wells[i].SetSelected(i == piece.Ink);
                    bool isNeeded = piece.Technique == DishTechnique.Mix && piece.IsMixInk(i);
                    _wellRings[i].SetState(isNeeded, i == piece.Ink, 0);
                }
            }
        }

        private bool TryUseGallery(StudioAction action)
        {
            if (action.Command == StudioCommand.ExportPhoto && _frame.Phase == StudioPhase.Table &&
                _frame.Table.Piece.IsComplete && _frame.IsPaused == false)
            {
                _isPhotoSaved = _archive.Export(_frame.Table, Camera.main);
                UpdateDishText(_frame);

                if (_isPhotoSaved == false)
                {
                    _tablePrompt.text = _copy.Pick("Не удалось сохранить фото", "Could not save the photo");
                }

                return true;
            }

            if (action.Command == StudioCommand.BrowseDish && _frame.Phase == StudioPhase.Album &&
                _frame.SelectedSet >= 0)
            {
                BrowseDish(_frame, (int)action.Value);
                return true;
            }

            return false;
        }
    }
}

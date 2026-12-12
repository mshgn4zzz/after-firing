using System.Collections.Generic;
using System.Threading;
using AfterFiring.Application;
using AfterFiring.Domain;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using static AfterFiring.Presentation.StudioLayout;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
        private readonly HashSet<PaintTool> _explainedWidths = new HashSet<PaintTool>();
        private RectTransform _hint;
        private Text _hintText;
        private int _hintRevision;
        private bool _isSpillExplained;

        private void BuildHint(RectTransform parent)
        {
            _hint = CreateNode("Brush tip", parent);
            _hintText = AddText("Instruction", _hint, "", 0f, 0f, 384f, 80f, 24, _paper);
            Stretch(_hintText.rectTransform);
            FitInstructions(false);
            _hint.gameObject.SetActive(false);
        }

        private void FitInstructions(bool isSizing)
        {
            if (isSizing)
            {
                Position(_brief.rectTransform, 44f, 175f, 396f, 54f);
                Position(_hint, 44f, 175f, 396f, 54f);
                _brief.alignment = TextAnchor.MiddleLeft;
                _hintText.alignment = TextAnchor.MiddleLeft;
                _brief.lineSpacing = 0.94f;
                _hintText.lineSpacing = 0.94f;
                return;
            }

            Position(_brief.rectTransform, 44f, 186f, 386f, 76f);
            Position(_hint, 44f, 186f, 384f, 80f);
            _brief.alignment = TextAnchor.UpperLeft;
            _hintText.alignment = TextAnchor.UpperLeft;
            _brief.lineSpacing = 1.08f;
            _hintText.lineSpacing = 1.15f;
        }

        private void RenderHint(StudioFrame frame, bool isNewHint, bool isStopped, bool isNewSpill)
        {
            bool isCleanup = isNewSpill && _isSpillExplained == false && frame.IsGuideVisible &&
                frame.Tool == PaintTool.Brush;

            if (isNewHint == false && isStopped == false && isCleanup == false)
            {
                return;
            }

            _hintRevision++;
            _brief.enabled = true;
            _hint.gameObject.SetActive(false);

            bool isGuideHidden = frame.IsGuideVisible == false && frame.Tool == PaintTool.Stencil;
            bool isTap = frame.Tool == PaintTool.Fill || frame.Tool == PaintTool.Stamp;

            if (frame.Phase != StudioPhase.Painting || frame.IsPaused || isGuideHidden)
            {
                return;
            }

            if (isCleanup)
            {
                _isSpillExplained = true;
                ShowTip(_copy.Pick("Сотри лишнее губкой", "Use the sponge to clean up the edges"));
                return;
            }

            if (isStopped)
            {
                ShowTip(_copy.Pick("Поверни круг за край", "Drag the wheel rim to turn it by hand"));
                return;
            }

            if (frame.Tip != BrushTip.Standard)
            {
                ShowTip(_copy.GetTipInstruction(frame.Tip, frame.IsPainted));
                return;
            }

            if (frame.IsFree && frame.IsPainted == false && frame.Tool == PaintTool.Brush)
            {
                ShowTip(_copy.Pick("Нажми на инструмент ещё раз, чтобы сменить насадку",
                    "Tap the selected tool again to change its tip"));
                return;
            }

            if (frame.StrokeSize != BrushSize.Fixed)
            {
                if (_explainedWidths.Add(frame.Tool))
                {
                    ShowTip(_copy.GetToolInstruction(frame.Tool));
                }

                return;
            }

            if (frame.Profile.AcceptedOrders == 3 && frame.Tool == PaintTool.Stencil && frame.IsPainted == false)
            {
                ShowTip(_copy.Pick("Нажми на трафарет ещё раз для повтора по кругу",
                    "Tap Stencil again to repeat strokes around the pot"));
                return;
            }

            if (isTap == false && (frame.IsPainted || frame.Profile.AcceptedOrders > 0))
            {
                return;
            }

            ShowTip(_copy.GetToolInstruction(frame.Tool));
        }

        private void ShowTip(string text)
        {
            _hintText.text = text;
            _brief.enabled = false;
            _hint.gameObject.SetActive(true);
            HideTipAsync(_hintRevision, destroyCancellationToken).Forget();
        }

        private async UniTask HideTipAsync(int revision, CancellationToken token)
        {
            bool isCancelled = await UniTask.Delay(3900, true, cancellationToken: token).SuppressCancellationThrow();

            if (isCancelled == false && _hintRevision == revision)
            {
                _brief.enabled = true;
                _hint.gameObject.SetActive(false);
            }
        }
    }
}

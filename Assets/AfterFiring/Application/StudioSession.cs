using System;
using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public class StudioSession
    {
        public const int CanvasWidth = 192;
        public const int CanvasHeight = 96;
        public const float FiringSeconds = 6f;

        private const float InitialSpin = 0.45f;
        private const float MeltingHeat = 0.60f;

        private readonly IStudioProgress _progress;
        private readonly GlazeOrder[] _orders = CreateOrders();
        private readonly GlazeKiln _kiln = new GlazeKiln();

        private StudioPhase _phase;
        private int _orderIndex;
        private int _glazeIndex;
        private int _completedCount;
        private float _spin = InitialSpin;
        private float _firingAge;
        private bool _isMelted;

        public StudioSession(IStudioProgress progress)
        {
            if (progress == null)
            {
                throw new ArgumentNullException(nameof(progress));
            }

            _progress = progress;
            _completedCount = Math.Clamp(_progress.LoadAcceptedOrders(), 0, _orders.Length);
            _orderIndex = GetStartingOrder();
            _glazeIndex = _orders[_orderIndex].FirstGlaze;
        }

        public GlazeCanvas Coating { get; } = new GlazeCanvas(CanvasWidth, CanvasHeight);
        public GlazeResult CurrentResult { get; private set; }
        public int Version { get; private set; }

        public StudioFrame GetFrame()
        {
            return new StudioFrame(_orders[_orderIndex], _phase, _orderIndex, _orders.Length, _glazeIndex, _spin,
                _firingAge / FiringSeconds, CurrentResult, Coating.HasGlaze, _completedCount);
        }

        public bool Paint(float u, float v, float seconds)
        {
            if (_phase != StudioPhase.Painting)
            {
                return false;
            }

            bool isFirstStroke = Coating.HasGlaze == false;
            if (Coating.Paint(u, v, _glazeIndex, seconds) == false)
            {
                return false;
            }

            if (isFirstStroke)
            {
                Version++;
            }

            return true;
        }

        public bool Tick(float seconds)
        {
            if (_phase != StudioPhase.Firing || float.IsFinite(seconds) == false || seconds <= 0f)
            {
                return false;
            }

            _firingAge = Math.Min(FiringSeconds, _firingAge + seconds);
            if (_isMelted == false && _firingAge >= FiringSeconds * MeltingHeat)
            {
                CurrentResult = _kiln.Fire(Coating, _orders[_orderIndex]);
                _isMelted = true;
            }

            if (_firingAge >= FiringSeconds)
            {
                _phase = StudioPhase.Result;
            }

            Version++;
            return true;
        }

        public bool Apply(StudioAction action)
        {
            bool isChanged;
            switch (action.Command)
            {
                case StudioCommand.Begin:
                    isChanged = TryBegin();
                    break;

                case StudioCommand.SelectGlaze:
                    isChanged = TrySelectGlaze(action.Value);
                    break;

                case StudioCommand.SetSpin:
                    isChanged = TrySetSpin(action.Value);
                    break;

                case StudioCommand.Clear:
                    isChanged = _phase == StudioPhase.Painting && Coating.Clear();
                    break;

                case StudioCommand.Fire:
                    isChanged = TryFire();
                    break;

                case StudioCommand.Retry:
                    isChanged = TryRetry();
                    break;

                case StudioCommand.Next:
                    isChanged = TryAcceptOrder();
                    break;

                default:
                    return false;
            }

            if (isChanged)
            {
                Version++;
            }

            return isChanged;
        }

        private static GlazeOrder[] CreateOrders()
        {
            return new[]
            {
                new GlazeOrder(VesselForm.Cup, "Чайная чашка",
                    "Сирень и мёд смешиваются в полосе под краем. Оставьте край матовым.",
                    0, 1, 0.56f, 0.79f, 0.89f),
                new GlazeOrder(VesselForm.Bowl, "Утренняя пиала",
                    "Селадон и мёд встречаются вокруг середины. Край должен остаться матовым.",
                    2, 1, 0.42f, 0.71f, 0.86f),
                new GlazeOrder(VesselForm.Vase, "Ваза для первой ветки",
                    "Сирень и селадон ложатся по плечу вазы. Горлышко оставьте матовым.",
                    0, 2, 0.48f, 0.76f, 0.85f)
            };
        }

        private bool TryBegin()
        {
            if (_phase != StudioPhase.Cover && _phase != StudioPhase.Complete)
            {
                return false;
            }

            BeginOrder(GetStartingOrder());
            return true;
        }

        private int GetStartingOrder()
        {
            if (_completedCount < _orders.Length)
            {
                return _completedCount;
            }

            return 0;
        }

        private void BeginOrder(int order)
        {
            _orderIndex = order;
            _glazeIndex = _orders[order].FirstGlaze;
            _spin = InitialSpin;
            _firingAge = 0f;
            _isMelted = false;
            CurrentResult = default;
            Coating.Clear();
            _phase = StudioPhase.Painting;
        }

        private bool TrySelectGlaze(float selection)
        {
            if (_phase != StudioPhase.Painting || float.IsFinite(selection) == false ||
                selection < 0f || selection >= GlazeCanvas.ChannelCount)
            {
                return false;
            }

            int glaze = (int)selection;
            if (glaze == _glazeIndex || glaze != selection)
            {
                return false;
            }

            _glazeIndex = glaze;
            return true;
        }

        private bool TrySetSpin(float spin)
        {
            if (_phase != StudioPhase.Painting || float.IsFinite(spin) == false)
            {
                return false;
            }

            spin = Math.Clamp(spin, 0f, 1f);
            if (spin == _spin)
            {
                return false;
            }

            _spin = spin;
            return true;
        }

        private bool TryFire()
        {
            if (_phase != StudioPhase.Painting || Coating.HasGlaze == false)
            {
                return false;
            }

            _phase = StudioPhase.Firing;
            return true;
        }

        private bool TryRetry()
        {
            if (_phase != StudioPhase.Result)
            {
                return false;
            }

            BeginOrder(_orderIndex);
            return true;
        }

        private bool TryAcceptOrder()
        {
            if (_phase != StudioPhase.Result)
            {
                return false;
            }

            int accepted = _orderIndex + 1;
            if (accepted > _completedCount)
            {
                _completedCount = accepted;
                _progress.SaveAcceptedOrders(_completedCount);
            }

            if (accepted >= _orders.Length)
            {
                _phase = StudioPhase.Complete;
            }
            else
            {
                BeginOrder(accepted);
            }

            return true;
        }
    }
}

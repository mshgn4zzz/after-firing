using AfterFiring.Application;
using AfterFiring.Art;
using AfterFiring.Domain;
using UnityEngine;
using UnityEngine.UI;
using static AfterFiring.Presentation.StudioLayout;

namespace AfterFiring.Presentation
{
    public partial class StudioView
    {
        private readonly DishPalette _tablePalette = new DishPalette();
        private readonly GlazeChip[] _wells = new GlazeChip[DishPiece.InkCount];
        private readonly GlazeRing[] _wellRings = new GlazeRing[DishPiece.InkCount];

        private RectTransform _tableRoot;
        private RectTransform _tableWork;
        private RectTransform _tableDish;
        private RectTransform _bench;
        private RectTransform _zoom;
        private RectTransform _wellRack;
        private RectTransform _dishMotor;
        private RawImage _filmTab;
        private KilnDial _dishDial;
        private WheelDialInput _dishDialInput;
        private DishContact _contact;
        private DishGuide _tableGuide;
        private DishPrinter _printer;
        private DishArchive _archive;
        private StudioButton _tableAlbum;
        private StudioButton _inspect;
        private StudioButton _advanceDish;
        private StudioButton _tableUndo;
        private StudioButton _retryDish;
        private StudioButton _export;
        private Text _tableTitle;
        private Text _tableStage;
        private Text _tablePrompt;
        private Text _tableMeter;
        private Text _sampleTitle;
        private Text _sampleClose;
        private Text _dishSpeed;
        private Text _dishSpeedName;
        private Text _fee;
        private RectTransform _feeCoin;

        public Texture Design => _printer.Image;
        public float Angle { get; private set; }

        private void Update()
        {
            if (_frame.Phase != StudioPhase.Table || _frame.IsPaused || _frame.Table.IsSampleOpen)
            {
                return;
            }

            TableSession table = _frame.Table;

            if (table.Piece.CanRotate() == false)
            {
                if (Angle != 0f && table.Piece.IsHeld == false)
                {
                    Angle = Mathf.MoveTowardsAngle(Angle, 0f, 420f * Time.deltaTime);
                    _tableDish.localRotation = Quaternion.Euler(0f, 0f, Angle);
                }

                return;
            }

            if (table.Spin01 <= WheelSpeed.StopThreshold)
            {
                return;
            }

            float rate = Mathf.Lerp(15f, 124f, table.Spin01);
            Angle = Mathf.Repeat(Angle - rate * Time.deltaTime, 360f);
            _tableDish.localRotation = Quaternion.Euler(0f, 0f, Angle);
            _contact.FollowWheel();
        }

        private void BuildTable()
        {
            _printer = new DishPrinter(_tablePalette);
            _archive = new DishArchive();
            _tableRoot = CreateNode("Tableware", _sheet);
            Stretch(_tableRoot);
            _tableWork = CreateNode("Porcelain on the wheel", _tableRoot);
            Stretch(_tableWork);
            BuildDishHeader();
            BuildDishArt();
            BuildDishButtons();
            BuildSample();
            BuildAlbum();
            FitTable();
        }

        private void FitTable()
        {
            if (_tableRoot == null || _frame.Table == null)
            {
                return;
            }

            TableSession table = _frame.Table;
            bool isPair = DishPlacement.IsPair(table.Piece.Technique, table.Piece.IsComplete, table.Task.Count);
            var placement = new DishPlacement(_sheet.rect.size, isPair);
            _bench.anchoredPosition = new Vector2(0f, placement.Offset);
            _bench.sizeDelta = new Vector2(PageWidth, Mathf.Min(587f, placement.Diameter + 68f));
            _tableDish.sizeDelta = Vector2.one * placement.Diameter;
            _filmTab.rectTransform.sizeDelta = Vector2.one * (placement.Diameter * 0.221f);
        }

        private void BuildDishHeader()
        {
            RectTransform header = PlaceBand(_tableWork, "Service", 0f, 276f);
            _tableStage = AddText("Dish stage", header, "", 44f, 8f, 326f, 92f, 23, _paper);
            _tableStage.resizeTextMinSize = 16;
            _tableTitle = AddDisplay("Set name", header, "", 40f, 66f, 392f, 111f, 60);
            _tableTitle.color = _paper;
            _tablePrompt = AddText("Dish prompt", header, "", 44f, 179f, 397f, 79f, 24, _paper);
            _tablePrompt.alignment = TextAnchor.UpperLeft;
            _tablePrompt.lineSpacing = 1.08f;
            _inspect = AddAction(header, "Show sample", StudioCommand.Sample, 446f, 91f, 240f, 176f);
            RectTransform sample = (RectTransform)_inspect.Label.transform.parent;
            RawImage image = AddPicture(sample, "Finished example", _printer.Sample);
            Position(image.rectTransform, 57f, 0f, 126f, 126f);
            AddPrint(sample, "Inspect", _atlas.Eye, 38f, 130f, 32f, 32f).color = _paper;
            Position(_inspect.Label.rectTransform, 82f, 120f, 149f, 52f);
            _inspect.Label.alignment = TextAnchor.MiddleLeft;
            _inspect.Label.resizeTextMaxSize = 20;
        }

        private void BuildDishArt()
        {
            _bench = CreateNode("Stand", _tableWork);
            _tableDish = CreateNode("Hand-painted ware", _bench);
            RectTransform overlay = CreateNode("Gesture marks", _tableDish);
            Stretch(overlay);
            _tableGuide = overlay.gameObject.AddComponent<DishGuide>();
            _tableGuide.raycastTarget = false;
            _filmTab = AddPicture(_tableDish, "Lift here", DishPrinter.Load("Grip"));
            RectTransform contact = CreateNode("Dish contact", _bench);
            Stretch(contact);
            Paint(contact, Color.clear, true);
            _contact = contact.gameObject.AddComponent<DishContact>();
            _contact.SetUp(_tableDish);
            _contact.Requested += OnRequested;
        }

        private void BuildDishButtons()
        {
            RectTransform footer = PlaceBand(_tableWork, "Glazing tools", 0f, 342f, true);
            _wellRack = CreateNode("Pick glaze", footer);
            Position(_wellRack, 35f, 38f, 348f, 135f);

            for (int i = 0; i < _wells.Length; i++)
            {
                BuildWell(i);
            }

            _dishMotor = CreateNode("Plate speed", footer);
            Position(_dishMotor, 482f, 3f, 212f, 175f);
            _dishDial = CreateDial(_dishMotor, 24f, -6f, 164f, _clay);
            _dishDial.name = "Plate dial";
            _dishDial.raycastTarget = true;
            _dishDialInput = _dishDial.gameObject.AddComponent<WheelDialInput>();
            _dishDialInput.Requested += OnRequested;
            _dishSpeed = AddText("Speed", _dishMotor, "", 70f, 56f, 72f, 40f, 21, _paper);
            _dishSpeed.alignment = TextAnchor.MiddleCenter;
            _dishSpeedName = AddText("Wheel title", _dishMotor, "", 0f, 136f, 212f, 32f, 19, _paper);
            _dishSpeedName.alignment = TextAnchor.MiddleCenter;
            _tableMeter = AddText("Dish meter", footer, "", 371f, 49f, 129f, 76f, 25, _paper);
            _tableMeter.font = _buttonFont;
            _tableMeter.alignment = TextAnchor.MiddleCenter;
            _tableUndo = BuildCorrection(footer, "Undo dish", StudioCommand.Undo, 30f, 190f, _atlas.Undo);
            _retryDish = BuildCorrection(footer, "Retry dish", StudioCommand.Retry, 30f, 190f, _atlas.Undo);
            _tableAlbum = BuildCorrection(footer, "Dish album", StudioCommand.Album, 166f, 190f, _atlas.Flower);
            _advanceDish = AddAction(footer, "Dish action", StudioCommand.AdvanceDish, 338f, 196f, 352f, 118f, true);
            _fee = AddText("Order fee", footer, "", 382f, 49f, 215f, 82f, 39, _clay);
            _fee.alignment = TextAnchor.MiddleRight;
            _fee.font = _buttonFont;
            _feeCoin = AddCoin(footer, 610f, 66f, 49f);
            _export = AddAction(footer, "Save photo", StudioCommand.ExportPhoto, 34f, 44f, 273f, 96f);
        }

        private void BuildWell(int index)
        {
            RectTransform node = CreateNode($"Ink {index + 1}", _wellRack);
            Position(node, index * 116f, 0f, 116f, 135f);
            Image hit = Paint(node, Color.clear, true);
            RectTransform sample = CreateNode("Well", node);
            Stretch(sample);
            RectTransform ring = CreateNode("Rim", sample);
            Position(ring, 6f, 10f, 104f, 104f);
            CenterGraphic(ring, 58f, 62f);
            _wellRings[index] = ring.gameObject.AddComponent<GlazeRing>();
            _wellRings[index].raycastTarget = false;
            _wellRings[index].color = _paper;
            RectTransform shape = CreateNode("Ink", sample);
            Position(shape, 8f, 12f, 100f, 100f);
            GlazeChip glaze = shape.gameObject.AddComponent<GlazeChip>();
            glaze.material = _swatchMaterial;
            glaze.raycastTarget = false;
            glaze.SetUp(_transfers, sample, index);
            _wells[index] = glaze;
            StudioControl action = node.gameObject.AddComponent<StudioControl>();
            action.SetUp(hit, sample, StudioCommand.SelectGlaze, index);
            ConnectControl(action);
        }

        private RectTransform BuildPaperWindow(string title, float height)
        {
            RectTransform window = CreateNode(title, _tableRoot);
            Stretch(window);
            RectTransform shade = CreateNode("Block input", window);
            shade.sizeDelta = Vector2.one * 4096f;
            Paint(shade, new Color32(9, 25, 40, 190), true);
            RectTransform body = CreateNode("Paper", window);
            body.sizeDelta = new Vector2(672f, height);
            AddPaper(body);
            return body;
        }

        private void BuildSample()
        {
            RectTransform picture = BuildPaperWindow("Enlarged design", 886f);
            _zoom = (RectTransform)picture.parent;
            _sampleTitle = AddDisplay("Model title", picture, "", 32f, 18f, 608f, 96f, 48);
            _sampleTitle.alignment = TextAnchor.MiddleCenter;
            RawImage largeSample = AddPicture(picture, "Zoom", _printer.Sample);
            Position(largeSample.rectTransform, 32f, 128f, 608f, 608f);
            AddRule("Bottom rule", picture, 32f, 778f, 608f, 1f, _line);
            _sampleClose = AddText("Close", picture, "", 32f, 780f, 608f, 94f, 25, _accent);
            _sampleClose.font = _buttonFont;
            _sampleClose.alignment = TextAnchor.MiddleCenter;
            RectTransform hit = CreateNode("Close sample", _zoom);
            Stretch(hit);
            Image area = Paint(hit, Color.clear, true);
            StudioControl close = hit.gameObject.AddComponent<StudioControl>();
            close.SetUp(area, picture, StudioCommand.Sample);
            ConnectControl(close);
            _zoom.gameObject.SetActive(false);
        }

        private static RawImage AddPicture(RectTransform parent, string name, Texture texture)
        {
            RectTransform node = CreateNode(name, parent);
            RawImage picture = node.gameObject.AddComponent<RawImage>();
            picture.texture = texture;
            picture.raycastTarget = false;
            return picture;
        }

        private void DisposeTable()
        {
            if (_contact != null)
            {
                _contact.Requested -= OnRequested;
            }

            if (_dishDialInput != null)
            {
                _dishDialInput.Requested -= OnRequested;
            }

            _printer?.Dispose();
            _archive?.Dispose();
        }
    }
}

using System;
using AfterFiring.Application;
using AfterFiring.Art;
using AfterFiring.Domain;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AfterFiring.Presentation
{
    public partial class DishPrinter : IDisposable
    {
        private const int Size = 768;
        private const int SampleSize = 512;

        private readonly Material _material;
        private readonly DishPalette _palette;
        private readonly Texture2D _bisque;
        private readonly Texture2D _plate;
        private readonly Texture2D _feather;
        private readonly Texture2D _lemons;
        private readonly Texture2D _mask;
        private readonly Texture2D _pigments;
        private readonly Vector4[] _targets = new Vector4[DishPiece.MaxTargets];
        private readonly Vector4[] _colors = new Vector4[DishPiece.MaxTargets];
        private readonly RenderTexture[] _layers = new RenderTexture[3];
        private readonly RenderTexture[] _draft = new RenderTexture[3];
        private readonly DishPiece[] _previous = new DishPiece[3];

        private BrushMask _previousMask;
        private WetGlaze _previousGlaze;
        private int _maskVersion = -1;
        private int _glazeVersion = -1;
        private TableSession _current;
        private DishPiece _sampleSource;
        private int _sampleInk = -1;
        private int _sampleLeaves = -1;
        private DishPiece _wetExample;
        private int _page;

        public DishPrinter(DishPalette palette)
        {
            if (palette == null)
            {
                throw new ArgumentNullException(nameof(palette));
            }

            _palette = palette;

            Shader shader = Resources.Load<Shader>("Shaders/Tableware/GlazeTable");

            if (shader == null || shader.isSupported == false)
            {
                throw new InvalidOperationException("The tableware shader is missing or unsupported.");
            }

            _material = new Material(shader);
            _material.SetTexture("_Leaf", Load("Leaves"));
            _material.SetTexture("_Ground", Load("Underglaze"));
            _material.SetTexture("_Decals", Load("Transfers"));
            _material.SetTexture("_Glints", Load("Glints"));
            _material.SetTexture("_Join", Load("Join"));
            _material.SetTexture("_Resist", Load("Resist"));
            _plate = Load("Plate");
            _bisque = Load("Bisque");
            _feather = Load("Feather");
            _lemons = Load("Lemons");
            _mask = CreateField(BrushMask.Size, TextureFormat.RGBA32);
            _pigments = CreateField(WetGlaze.Size, TextureFormat.RGBA32);
            Sample = CreateSurface(SampleSize);
        }

        public RenderTexture Image { get; private set; }
        public RenderTexture Sample { get; }

        public static Texture2D Load(string name)
        {
            Texture2D result = Resources.Load<Texture2D>("Textures/Tableware/" + name);

            if (result == null)
            {
                throw new InvalidOperationException($"Missing tableware layer {name}.");
            }

            return result;
        }

        public void Dispose()
        {
            Object.Destroy(_material);
            Object.Destroy(_mask);
            Object.Destroy(_pigments);
            Object.Destroy(Sample);

            foreach (RenderTexture item in _layers)
            {
                if (item != null)
                {
                    Object.Destroy(item);
                }
            }
        }

        public void Render(TableSession table)
        {
            bool isNew = table != _current;
            _current = table;
            SetTransfer(table.Set, table.Order);
            DishPiece piece = table.Piece;
            bool isNewLeaf = piece.Technique == DishTechnique.Branch && piece.Count != _sampleLeaves;

            if (isNew || _sampleSource != piece || _sampleInk != piece.Ink || isNewLeaf || Sample.IsCreated() == false)
            {
                DrawExample(table);
                _sampleSource = piece;
                _sampleInk = piece.Ink;
                _sampleLeaves = piece.Count;
            }

            for (int index = 0; index <= table.Step; index++)
            {
                DishPiece part = table.GetPiece(index);

                if (_layers[index] == null)
                {
                    _layers[index] = CreateSurface(Size);
                }

                if (index == table.Step || _previous[index] != part || _layers[index].IsCreated() == false)
                {
                    Print(part, index, _layers);
                    _previous[index] = part;
                }
            }

            Image = _layers[table.Step];

            if (piece.IsComplete && table.Task.Count == 2 && piece.Technique != DishTechnique.Stamp)
            {
                if (_layers[2] == null)
                {
                    _layers[2] = CreateSurface(Size);
                }

                PrintPair(_layers[0], _layers[1], _layers[2], DishPlacement.PairOffset,
                    DishPlacement.PairScale, 0f, 0f);
                Image = _layers[2];
            }
        }

        public void DrawMedallion(int set, RenderTexture target)
        {
            SetTransfer(set, 0);
            var piece = new DishPiece(DishTechnique.Beads, set, default);
            _palette.SetColors(_material, piece, _page);
            _material.SetVector("_State", Vector4.zero);
            Draw(_plate, target, "Medallion");
        }

        private static RenderTexture CreateSurface(int size)
        {
            var image = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            image.wrapMode = TextureWrapMode.Clamp;
            image.filterMode = FilterMode.Bilinear;
            return image;
        }

        private static Texture2D CreateField(int size, TextureFormat format)
        {
            var texture = new Texture2D(size, size, format, false, true);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            return texture;
        }

        private void SetTransfer(int set, int order)
        {
            _page = set / SetCatalogue.PerCollection;
            float x = set % SetCatalogue.PerCollection / (float)SetCatalogue.PerCollection;
            float y = (SetCatalogue.Collections - 1 - _page) / (float)SetCatalogue.Collections;
            float lemonBlend = 0f;

            if (set == 0)
            {
                lemonBlend = 1f;
            }

            _material.SetVector("_Tile", new Vector4(x, y, lemonBlend, 6 + (set + 2 * order) % 7));
        }

        private void DrawExample(TableSession table)
        {
            int last = table.Task.Count - 1;
            LeafPrint print = table.Piece.Print;
            bool isPair = last == 1 && table.Task.Second != DishTechnique.Stamp;

            try
            {
                for (int index = 0; index <= last; index++)
                {
                    DishPiece part;

                    if (index == last && isPair == false)
                    {
                        _draft[index] = Sample;
                    }
                    else
                    {
                        _draft[index] = RenderTexture.GetTemporary(SampleSize, SampleSize, 0,
                            RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                        _draft[index].wrapMode = TextureWrapMode.Clamp;
                    }

                    if (index < table.Step)
                    {
                        part = table.GetPiece(index);
                    }
                    else
                    {
                        int ink = 0;

                        if (index == table.Step)
                        {
                            ink = table.Piece.Ink;
                        }

                        DishTechnique technique = table.Task.GetStep(index);
                        int variant = table.GetVariant(index);

                        if (technique == DishTechnique.Marble && _wetExample != null && _wetExample.Ink == ink)
                        {
                            part = _wetExample;
                        }
                        else
                        {
                            part = DishPiece.CreatePreview(technique, variant, print, ink);

                            if (technique == DishTechnique.Marble)
                            {
                                _wetExample = part;
                            }
                        }
                    }

                    Print(part, index, _draft);
                }

                if (isPair)
                {
                    PrintPair(_draft[0], _draft[1], Sample, DishPlacement.PairOffset, DishPlacement.PairScale, 0f, 0f);
                }
            }
            finally
            {
                for (int index = 0; index <= last; index++)
                {
                    if (_draft[index] != null && _draft[index] != Sample)
                    {
                        RenderTexture.ReleaseTemporary(_draft[index]);
                    }

                    _draft[index] = null;
                }
            }
        }

        private void UpdateField(DishPiece piece)
        {
            if (piece.Mask != null)
            {
                if (_previousMask != piece.Mask || _maskVersion != piece.Mask.Revision)
                {
                    _mask.LoadRawTextureData(piece.Mask.Pixels);
                    _mask.Apply(false);
                    _maskVersion = piece.Mask.Revision;
                    _previousMask = piece.Mask;
                }

                _material.SetTexture("_Field", _mask);
            }
            else if (piece.Wet != null)
            {
                if (_previousGlaze != piece.Wet || _glazeVersion != piece.Wet.Revision)
                {
                    _pigments.LoadRawTextureData(piece.Wet.Pixels);
                    _pigments.Apply(false);
                    _glazeVersion = piece.Wet.Revision;
                    _previousGlaze = piece.Wet;
                }

                _material.SetTexture("_Field", _pigments);
            }
            else
            {
                _material.SetTexture("_Field", Texture2D.blackTexture);
            }
        }

        private void Draw(Texture source, RenderTexture target, string pass)
        {
            int index = _material.FindPass(pass);

            if (index < 0)
            {
                throw new InvalidOperationException($"Tableware shader has no {pass} pass.");
            }

            RenderTexture previous = RenderTexture.active;
            bool isLinear = GL.sRGBWrite;

            try
            {
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(source, target, _material, index);
            }
            finally
            {
                GL.sRGBWrite = isLinear;
                RenderTexture.active = previous;
            }
        }
    }
}

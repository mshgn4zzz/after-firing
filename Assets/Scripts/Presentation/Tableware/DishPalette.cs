using AfterFiring.Domain;
using UnityEngine;

namespace AfterFiring.Presentation
{
    public class DishPalette
    {
        private readonly Vector4[] _tones = new Vector4[DishPiece.MaxTargets];

        private readonly Color32[] _resist =
        {
            new Color32(24, 76, 129, 255), new Color32(8, 121, 120, 255), new Color32(184, 65, 50, 255)
        };

        private readonly Color32[] _leaf =
        {
            new Color32(22, 117, 97, 255), new Color32(25, 85, 135, 255), new Color32(120, 134, 40, 255)
        };

        private readonly Color32[] _wet =
        {
            new Color32(30, 81, 145, 255), new Color32(193, 70, 53, 255), new Color32(70, 52, 108, 255)
        };

        private readonly Color32[] _water =
        {
            new Color32(80, 196, 191, 255), new Color32(255, 180, 58, 255), new Color32(189, 137, 196, 255)
        };

        private readonly Color32[] _pool =
        {
            new Color32(7, 115, 121, 255), new Color32(202, 100, 32, 255), new Color32(38, 89, 138, 255)
        };

        private readonly Color32[] _centre =
        {
            new Color32(255, 195, 71, 255), new Color32(255, 222, 117, 255), new Color32(255, 152, 96, 255)
        };

        private readonly Color32[] _glazes =
        {
            new Color32(21, 86, 124, 255), new Color32(14, 131, 117, 255), new Color32(220, 99, 68, 255),
            new Color32(32, 105, 121, 255), new Color32(151, 164, 52, 255), new Color32(243, 163, 36, 255),
            new Color32(201, 80, 77, 255), new Color32(116, 56, 68, 255), new Color32(230, 146, 34, 255),
            new Color32(38, 118, 94, 255), new Color32(85, 96, 38, 255), new Color32(47, 64, 87, 255),
            new Color32(26, 85, 121, 255), new Color32(220, 102, 61, 255), new Color32(55, 169, 166, 255),
            new Color32(32, 110, 75, 255), new Color32(182, 87, 111, 255), new Color32(93, 72, 131, 255),
            new Color32(30, 76, 133, 255), new Color32(33, 137, 130, 255), new Color32(200, 74, 37, 255),
            new Color32(125, 68, 112, 255), new Color32(237, 130, 67, 255), new Color32(46, 81, 115, 255),
            new Color32(26, 92, 130, 255), new Color32(191, 85, 50, 255), new Color32(74, 130, 91, 255),
            new Color32(11, 124, 119, 255), new Color32(221, 100, 79, 255), new Color32(71, 78, 152, 255)
        };

        public DishPalette()
        {
            for (int i = 0; i < _resist.Length; i++)
            {
                Color ink = _resist[i];
                _tones[i] = ink.linear;
                _tones[i + 3] = GetShade(ink).linear;
                _tones[i + 6] = GetLight(ink).linear;
            }
        }

        public Color GetColor(DishTechnique technique, int collection, int ink)
        {
            switch (technique)
            {
                case DishTechnique.Resist:
                    return _resist[ink];

                case DishTechnique.Branch:
                    return _leaf[ink];

                case DishTechnique.Marble:
                    return _wet[ink];

                default:
                    return _glazes[collection * 3 + ink];
            }
        }

        public void SetColors(Material material, DishPiece piece, int collection)
        {
            int ink = piece.Ink;
            DishTechnique technique = piece.Technique;

            if (technique == DishTechnique.Signature)
            {
                ink = 0;
            }

            Color color = GetColor(technique, collection, ink);
            Color next = GetColor(technique, collection, (ink + 1) % 3);
            Color last = GetColor(technique, collection, (ink + 2) % 3);
            Color accent = _centre[0];

            if (technique == DishTechnique.Resist)
            {
                material.SetVectorArray("_Pigment", _tones);
            }
            else if (technique == DishTechnique.Marble)
            {
                next = _water[ink];
                last = _pool[ink];
                accent = _centre[ink];
            }
            else if (technique == DishTechnique.Mix)
            {
                next = color;

                if (piece.BaseInk >= 0)
                {
                    color = GetColor(technique, collection, piece.BaseInk);
                }
            }

            material.SetVector("_Ink", color.linear);
            material.SetVector("_LightInk", GetLight(color).linear);
            material.SetVector("_DarkInk", GetShade(color).linear);
            material.SetVector("_Second", next.linear);
            material.SetVector("_Third", last.linear);
            material.SetVector("_Fourth", accent.linear);
        }

        private static Color GetLight(Color color)
        {
            return Color.Lerp(color, new Color32(181, 219, 211, 255), 0.21f);
        }

        private static Color GetShade(Color color)
        {
            return Color.Lerp(color, new Color32(13, 30, 49, 255), 0.42f);
        }
    }
}

using System;
using AfterFiring.Domain;
using UnityEngine;

namespace AfterFiring.Art
{
    public static class GlazePalette
    {
        public static Color32 GetColor(Pigment pigment)
        {
            switch (pigment)
            {
                case Pigment.Lilac:
                    return new Color32(167, 118, 205, 255);

                case Pigment.Honey:
                    return new Color32(238, 172, 78, 255);

                case Pigment.Jade:
                    return new Color32(70, 165, 118, 255);

                case Pigment.Lagoon:
                    return new Color32(0, 157, 167, 255);

                case Pigment.Coral:
                    return new Color32(240, 85, 72, 255);

                case Pigment.Lemon:
                    return new Color32(255, 220, 59, 255);

                case Pigment.Indigo:
                    return new Color32(45, 70, 161, 255);

                case Pigment.Rose:
                    return new Color32(227, 71, 133, 255);

                case Pigment.Mint:
                    return new Color32(133, 224, 172, 255);

                case Pigment.Tangerine:
                    return new Color32(247, 117, 36, 255);

                case Pigment.Sky:
                    return new Color32(88, 192, 244, 255);

                case Pigment.Plum:
                    return new Color32(112, 52, 124, 255);

                case Pigment.Celadon:
                    return new Color32(144, 203, 195, 255);

                case Pigment.Terracotta:
                    return new Color32(178, 76, 43, 255);

                case Pigment.Blackberry:
                    return new Color32(104, 35, 75, 255);

                case Pigment.Cobalt:
                    return new Color32(27, 55, 102, 255);

                case Pigment.Pistachio:
                    return new Color32(165, 187, 69, 255);

                case Pigment.Apricot:
                    return new Color32(253, 162, 119, 255);

                default:
                    throw new ArgumentOutOfRangeException(nameof(pigment));
            }
        }
    }
}

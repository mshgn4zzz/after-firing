using UnityEngine;

namespace AfterFiring.Presentation
{
    public static class GlazePalette
    {
        public static Color GetColor(int glaze)
        {
            switch (glaze)
            {
                case 0:
                    return new Color32(167, 118, 205, 255);

                case 1:
                    return new Color32(238, 172, 78, 255);

                default:
                    return new Color32(85, 165, 148, 255);
            }
        }

        public static string GetName(int glaze)
        {
            switch (glaze)
            {
                case 0:
                    return "Сирень";

                case 1:
                    return "Мёд";

                default:
                    return "Селадон";
            }
        }
    }
}

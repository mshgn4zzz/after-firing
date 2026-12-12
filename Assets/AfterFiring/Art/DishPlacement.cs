using AfterFiring.Domain;
using UnityEngine;

namespace AfterFiring.Art
{
    public readonly struct DishPlacement
    {
        public const float PairScale = 0.47f;
        public const float PairOffset = 0.488f;

        private const float Header = 245f;
        private const float Controls = 342f;
        private const float WheelExtension = 0.31f;
        private const float SingleRadius = 1.253f;
        private const float PairRadius = 1.346f;

        public DishPlacement(Vector2 area, bool isPair)
        {
            float room = (area.y - Header - Controls) / (1f + WheelExtension);
            float diameter = Mathf.Min(area.x * 0.739f, room, 560f);
            float radius = SingleRadius;

            if (isPair)
            {
                diameter = Mathf.Min(area.x * 0.911f, room * 1.23f, 706f);
                radius = PairRadius;
            }

            Diameter = diameter;
            Radius = radius;
            Offset = (Controls - Header + diameter * WheelExtension) * 0.5f;
        }

        public float Diameter { get; }
        public float Radius { get; }
        public float Offset { get; }

        public static bool IsPair(DishTechnique technique, bool isFinished, int count)
        {
            return technique == DishTechnique.Bridge || technique == DishTechnique.Twins ||
                technique == DishTechnique.Inlay || (isFinished && count == 2 && technique != DishTechnique.Stamp);
        }

        public static float GetSpacing(float distance)
        {
            return 0.408f + Mathf.Min(0.54f, distance) * 0.283f;
        }
    }
}

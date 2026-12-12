using System;
using System.Numerics;

namespace AfterFiring.Domain
{
    public class DishPath
    {
        public const int Subdivisions = 4;
        public const int Segments = DishPiece.MaxTargets * Subdivisions;

        private const float Tolerance = 0.116f;

        private readonly Vector2[] _points = new Vector2[Segments];
        private readonly bool[] _painted = new bool[Segments];

        public DishPath(DishTechnique technique, int variant)
        {
            for (int i = 0; i < Segments; i++)
            {
                _points[i] = GetPoint(technique, variant, (i + 0.5f) / Segments);
            }
        }

        public static Vector2 GetPoint(DishTechnique technique, int variant, float progress)
        {
            float phase = variant / 8 % 12 * DishGeometry.Turn / 12f;
            float angle = DishGeometry.Turn * progress;

            if (technique == DishTechnique.Bridge)
            {
                float extent = (progress - 0.5f) * 1.65f;
                float waves = 1f + (variant % 4) * 0.25f;
                float height = (0.106f + (variant % 3) * 0.041f) * MathF.Sin(angle * waves + phase);

                return new Vector2(extent, height);
            }

            float x = 1.34f * (progress - 0.5f);

            switch (variant % 8)
            {
                case 0:
                    return DishGeometry.GetPolar(phase + angle * 1.26f, 0.11f + 0.65f * progress);

                case 1:
                    float wave = 0.246f * MathF.Sin(phase + angle * 1.52f);

                    return DishGeometry.Rotate(new Vector2(x, wave), phase * 0.5f);

                case 2:
                    float width = 0.667f * MathF.Pow(MathF.Sin(angle), 3f);
                    float depth = -0.51f * MathF.Cos(angle) + 0.21f * MathF.Cos(2f * angle) +
                        0.079f * MathF.Cos(3f * angle) + 0.038f * MathF.Cos(4f * angle);

                    return new Vector2(width, depth - 0.054f);

                case 3:
                    float petal = 0.511f + 0.177f * MathF.Cos(5f * angle);

                    return DishGeometry.GetPolar(phase + angle, petal);

                case 4:
                    var loop = new Vector2(0.657f * MathF.Sin(angle), 0.306f * MathF.Sin(2f * angle));

                    return DishGeometry.Rotate(loop, phase * 0.5f);

                case 5:
                    float shell = 0.49f + 0.093f * MathF.Cos(6f * angle);

                    return DishGeometry.GetPolar(phase + angle, shell);

                case 6:
                    float sag = 0.38f - 0.59f * MathF.Sin(progress * MathF.PI);
                    float fringe = 0.111f * MathF.Cos(3f * angle);

                    return DishGeometry.Rotate(new Vector2(x, sag + fringe), phase);

                default:
                    var leaf = new Vector2(0.74f * MathF.Cos(angle), 0.297f * MathF.Sin(angle));
                    leaf.Y *= 0.62f + 0.38f * MathF.Abs(MathF.Sin(angle));

                    return DishGeometry.Rotate(leaf, phase);
            }
        }

        public bool IsCovered(int index)
        {
            return _painted[index];
        }

        public bool IsGroupComplete(int group)
        {
            int start = group * Subdivisions;

            for (int i = start; i < start + Subdivisions; i++)
            {
                if (_painted[i] == false)
                {
                    return false;
                }
            }

            return true;
        }

        public Vector2 FindGap()
        {
            for (int i = 0; i < Segments; i++)
            {
                if (_painted[i] == false)
                {
                    return _points[i];
                }
            }

            return _points[^1];
        }

        public void Trace(Vector2 start, Vector2 end)
        {
            Vector2 delta = end - start;

            for (int i = 0; i < Segments; i++)
            {
                if (_painted[i] == false &&
                    DishGeometry.MeasureDistanceSquared(_points[i], start, delta) < Tolerance * Tolerance)
                {
                    _painted[i] = true;
                }
            }
        }
    }
}

using System;
using System.Numerics;

namespace AfterFiring.Domain
{
    public static class DishGeometry
    {
        public const float Turn = MathF.PI * 2f;
        public const float Sector = Turn / 6f;
        public const float SnapAngle = MathF.PI / 31f;
        public const float DropRing = 0.632f;

        public static Vector2 GetPolar(float angle, float radius)
        {
            return new Vector2(MathF.Sin(angle) * radius, -MathF.Cos(angle) * radius);
        }

        public static Vector2 Rotate(Vector2 value, float angle)
        {
            float sine = MathF.Sin(angle);
            float cosine = MathF.Cos(angle);
            return new Vector2(cosine * value.X - sine * value.Y, sine * value.X + cosine * value.Y);
        }

        public static float GetSector(float angle)
        {
            return MathF.Round(angle / Sector) * Sector;
        }

        public static float GetAngle(Vector2 point)
        {
            return MathF.Atan2(point.X, -point.Y);
        }

        public static float GetRotation(Vector2 origin, Vector2 previous, Vector2 point)
        {
            if (origin.LengthSquared() < 0.0361f || point.LengthSquared() < 0.0256f ||
                previous.LengthSquared() < 0.0256f)
            {
                return (point.X - previous.X) * 1.3f;
            }

            return MathF.IEEERemainder(GetAngle(point) - GetAngle(previous), Turn);
        }

        public static Vector2 GuideNib(Vector2 point)
        {
            float radius = point.Length();

            if (radius < 0.01f)
            {
                return point;
            }

            float assistance = Math.Clamp(1f - MathF.Abs(radius - DropRing) / 0.28f, 0f, 1f);
            float distance = radius + (DropRing - radius) * MathF.Sqrt(assistance) * 0.77f;
            return point * (distance / radius);
        }

        public static float MeasureDistanceSquared(Vector2 point, Vector2 from, Vector2 delta)
        {
            float length = delta.LengthSquared();

            if (length <= 0.000001f)
            {
                return Vector2.DistanceSquared(point, from);
            }

            float along = Math.Clamp(Vector2.Dot(point - from, delta) / length, 0f, 1f);
            return Vector2.DistanceSquared(point, from + along * delta);
        }
    }
}

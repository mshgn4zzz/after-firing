using System;
using AfterFiring.Domain;
using UnityEngine;

namespace AfterFiring.Art
{
    public class VesselProfile
    {
        public const int Foot = 4;

        private VesselProfile(Vector2[] outline, int rim, float sketchHeight)
        {
            if (outline == null || rim <= Foot || rim >= outline.Length - 1 || outline[rim].y <= 0f)
            {
                throw new ArgumentException("The vessel needs a foot, a rim and a return along the inside wall.");
            }

            Outline = outline;
            Rim = rim;
            FirstPaintable = Foot;
            LastPaintable = rim;
            Height = outline[rim].y;
            SketchHeight = sketchHeight;
        }

        public Vector2[] Outline { get; }
        public int Rim { get; }
        public int FirstPaintable { get; private set; }
        public int LastPaintable { get; private set; }
        public float Height { get; }
        public float SketchHeight { get; }
        public Vector2[] Handle { get; private set; }
        public bool IsDoubleHandle { get; private set; }
        public Vector2[] Lid { get; private set; }
        public Vector3[] Spout { get; private set; }
        public int Flutes { get; private set; }

        public static VesselProfile Create(VesselForm form)
        {
            switch (form)
            {
                case VesselForm.Amphora:
                    return CreateAmphora();

                case VesselForm.Teapot:
                    return CreateTeapot();

                case VesselForm.Coupe:
                    return CreateCoupe();

                case VesselForm.Bottle:
                    return CreateBottle();

                default:
                    return null;
            }
        }

        public float GetGlazeHeight(float height)
        {
            float start = Outline[FirstPaintable].y;
            float end = Outline[LastPaintable].y;

            return Mathf.InverseLerp(start, end, height * Height);
        }

        private static VesselProfile CreateAmphora()
        {
            Vector2[] outline =
            {
                new(0f, .046f), new(.32f, .046f), new(.408f, .008f), new(.451f, .008f),
                new(.48f, .042f), new(.468f, .091f), new(.388f, .147f), new(.429f, .233f),
                new(.565f, .422f), new(.731f, .737f), new(.822f, 1.048f), new(.81f, 1.256f),
                new(.725f, 1.403f), new(.553f, 1.513f), new(.414f, 1.577f), new(.347f, 1.688f),
                new(.325f, 1.896f), new(.381f, 2.026f), new(.453f, 2.063f), new(.468f, 2.112f),
                new(.439f, 2.142f), new(.388f, 2.131f), new(.314f, 2.038f), new(.259f, 1.908f),
                new(.28f, 1.657f), new(.361f, 1.511f), new(.635f, 1.38f), new(.732f, 1.231f),
                new(.736f, 1.056f), new(.641f, .758f), new(.497f, .468f), new(.334f, .25f),
                new(.232f, .191f), new(0f, .188f)
            };

            Vector2[] handle =
            {
                new(.302f, 1.905f), new(.448f, 1.913f), new(.627f, 1.929f), new(.795f, 1.867f),
                new(.889f, 1.734f), new(.915f, 1.583f), new(.886f, 1.418f), new(.785f, 1.278f),
                new(.738f, 1.238f)
            };

            return new VesselProfile(outline, 20, 114f) { Handle = handle, IsDoubleHandle = true };
        }

        private static VesselProfile CreateTeapot()
        {
            Vector2[] outline =
            {
                new(0f, .046f), new(.407f, .046f), new(.47f, .007f), new(.535f, .007f),
                new(.562f, .056f), new(.567f, .113f), new(.756f, .208f), new(.901f, .39f),
                new(.982f, .632f), new(.99f, .808f), new(.928f, 1.022f), new(.807f, 1.204f),
                new(.637f, 1.337f), new(.534f, 1.37f), new(.514f, 1.424f), new(.538f, 1.46f),
                new(.528f, 1.494f), new(.475f, 1.493f), new(.442f, 1.37f), new(.524f, 1.301f),
                new(.741f, 1.14f), new(.863f, .958f), new(.906f, .712f), new(.83f, .454f),
                new(.632f, .256f), new(.418f, .184f), new(0f, .184f)
            };

            Vector2[] handle =
            {
                new(.673f, 1.197f), new(.882f, 1.33f), new(1.122f, 1.369f), new(1.317f, 1.271f),
                new(1.408f, 1.081f), new(1.373f, .847f), new(1.267f, .643f), new(1.095f, .477f),
                new(.942f, .405f), new(.855f, .403f)
            };

            Vector2[] lid =
            {
                new(0f, 1.41f), new(.352f, 1.41f), new(.426f, 1.422f), new(.447f, 1.493f),
                new(.56f, 1.506f), new(.569f, 1.54f), new(.541f, 1.568f), new(.424f, 1.642f),
                new(.272f, 1.699f), new(.103f, 1.722f), new(.085f, 1.766f), new(.138f, 1.832f),
                new(.139f, 1.89f), new(.086f, 1.938f), new(0f, 1.945f)
            };

            Vector3[] spout =
            {
                new(-.706f, .597f, .269f), new(-.875f, .64f, .253f), new(-1.022f, .724f, .213f),
                new(-1.123f, .845f, .166f), new(-1.192f, .991f, .139f), new(-1.253f, 1.139f, .117f),
                new(-1.318f, 1.264f, .108f), new(-1.392f, 1.357f, .119f), new(-1.464f, 1.413f, .143f)
            };

            return new VesselProfile(outline, 16, 82f) { Handle = handle, Lid = lid, Spout = spout };
        }

        private static VesselProfile CreateCoupe()
        {
            Vector2[] outline =
            {
                new(0f, .042f), new(.398f, .042f), new(.49f, .008f), new(.538f, .008f),
                new(.592f, .041f), new(.577f, .087f), new(.433f, .121f), new(.262f, .17f),
                new(.181f, .222f), new(.159f, .301f), new(.216f, .369f), new(.396f, .431f),
                new(.62f, .49f), new(.815f, .593f), new(.964f, .748f), new(1.063f, .934f),
                new(1.14f, 1.123f), new(1.238f, 1.29f), new(1.251f, 1.344f), new(1.213f, 1.372f),
                new(1.169f, 1.336f), new(1.07f, 1.149f), new(.999f, .955f), new(.871f, .765f),
                new(.654f, .61f), new(.438f, .552f), new(.203f, .534f), new(0f, .533f)
            };

            return new VesselProfile(outline, 19, 84f) { Flutes = 12, FirstPaintable = 13 };
        }

        private static VesselProfile CreateBottle()
        {
            Vector2[] outline =
            {
                new(0f, .038f), new(.43f, .038f), new(.536f, .006f), new(.594f, .006f),
                new(.63f, .047f), new(.649f, .126f), new(.672f, .454f), new(.67f, .894f),
                new(.661f, 1.197f), new(.626f, 1.343f), new(.565f, 1.431f), new(.392f, 1.56f),
                new(.283f, 1.66f), new(.245f, 1.784f), new(.239f, 1.975f), new(.281f, 2.028f),
                new(.29f, 2.127f), new(.252f, 2.167f), new(.201f, 2.16f), new(.18f, 2.105f),
                new(.179f, 1.873f), new(.202f, 1.681f), new(.266f, 1.575f), new(.483f, 1.411f),
                new(.565f, 1.302f), new(.59f, 1.048f), new(.588f, .45f), new(.525f, .216f),
                new(.352f, .146f), new(0f, .146f)
            };

            return new VesselProfile(outline, 17, 114f) { LastPaintable = 12 };
        }
    }
}

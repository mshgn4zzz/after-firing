using System;

namespace AfterFiring.Domain
{
    [Serializable]
    public struct LeafPrint
    {
        public LeafStroke Left;
        public LeafStroke Right;

        public LeafPrint(LeafStroke left, LeafStroke right)
        {
            Left = left;
            Right = right;
        }

        public static LeafPrint CreateSample()
        {
            return new LeafPrint(LeafStroke.GetSample(0), LeafStroke.GetSample(1));
        }

        public LeafPrint GetUsable()
        {
            if (Left.IsValid(0) && Right.IsValid(1))
            {
                return this;
            }

            return CreateSample();
        }
    }
}

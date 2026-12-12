using System;
using AfterFiring.Domain;

namespace AfterFiring.Application
{
    [Serializable]
    public struct DishDraft
    {
        public int Set;
        public int Order;
        public LeafPrint Print;
        public int[] Journal;
    }
}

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

        public DishTechnique GetCurrentTechnique(DishTask task)
        {
            if (Journal == null || task.Count < 2)
            {
                return task.First;
            }

            int step = 0;

            foreach (int code in Journal)
            {
                if (DishJournal.ReadKind(code) == DishEntry.Advance && step + 1 < task.Count)
                {
                    step++;
                }
            }

            return task.GetStep(step);
        }
    }
}

using System;

namespace AfterFiring.Domain
{
    public readonly struct DishTask
    {
        public DishTask(DishTechnique first, DishTechnique second = DishTechnique.None,
            DishTechnique assembly = DishTechnique.None)
        {
            if (first == DishTechnique.None || first >= DishTechnique.Align || second >= DishTechnique.Align)
            {
                throw new ArgumentOutOfRangeException(nameof(first));
            }

            if (assembly != DishTechnique.None && (second == DishTechnique.None || assembly < DishTechnique.Align))
            {
                throw new ArgumentOutOfRangeException(nameof(assembly));
            }

            First = first;
            Second = second;
            Assembly = assembly;
            Count = 1;

            if (second != DishTechnique.None)
            {
                Count++;
            }

            if (assembly != DishTechnique.None)
            {
                Count++;
            }
        }

        public DishTechnique First { get; }
        public DishTechnique Second { get; }
        public DishTechnique Assembly { get; }
        public int Count { get; }

        public DishTechnique GetStep(int index)
        {
            switch (index)
            {
                case 0:
                    return First;

                case 1:
                    return Second;

                case 2:
                    return Assembly;

                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}

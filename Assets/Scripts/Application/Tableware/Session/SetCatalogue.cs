using System;
using AfterFiring.Domain;
using static AfterFiring.Domain.DishTechnique;

namespace AfterFiring.Application
{
    public class SetCatalogue
    {
        public const int Collections = 10;
        public const int PerCollection = 8;
        public const int MainSets = 6;
        public const int SetCount = Collections * PerCollection;

        private readonly DishTask[][] _sets =
        {
            new DishTask[]
            {
                new DishTask(Resist, Branch, Align),
                new DishTask(Beads),
                new DishTask(Branch, Stamp)
            },
            new DishTask[]
            {
                new DishTask(Marble, Stamp),
                new DishTask(Stamp),
                new DishTask(Beads),
                new DishTask(Marble, Marble, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Beads),
                new DishTask(Branch, Stamp),
                new DishTask(Resist),
                new DishTask(Branch, Beads),
                new DishTask(Beads, Branch, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Stamp),
                new DishTask(Branch),
                new DishTask(Beads, Branch, Inlay),
                new DishTask(Beads),
                new DishTask(Branch, Stamp),
                new DishTask(Resist, Branch, Align)
            },
            new DishTask[]
            {
                new DishTask(Resist),
                new DishTask(Resist, Dip),
                new DishTask(Signature, Beads),
                new DishTask(Dip, Stamp),
                new DishTask(Dip, Resist, Lift)
            },
            new DishTask[]
            {
                new DishTask(Beads),
                new DishTask(Dip, Stamp),
                new DishTask(Branch, Marble, Align),
                new DishTask(Resist),
                new DishTask(Signature, Branch),
                new DishTask(Branch, Resist, Lift)
            },
            new DishTask[]
            {
                new DishTask(Branch),
                new DishTask(Dip, Stamp),
                new DishTask(Branch, Branch, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Beads),
                new DishTask(Dip, Marble),
                new DishTask(Marble, Dip, Bridge),
                new DishTask(Stamp),
                new DishTask(Resist, Dip),
                new DishTask(Dip, Marble, Twins)
            },
            new DishTask[]
            {
                new DishTask(Dip),
                new DishTask(Dip, Beads),
                new DishTask(Beads, Dip),
                new DishTask(Dip, Stamp),
                new DishTask(Dip, Dip, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Dip),
                new DishTask(Beads, Dip),
                new DishTask(Dip, Resist, Twins),
                new DishTask(Stamp),
                new DishTask(Dip, Branch),
                new DishTask(Beads),
                new DishTask(Dip, Dip, Align)
            },
            new DishTask[]
            {
                new DishTask(Beads),
                new DishTask(Dip),
                new DishTask(Beads, Stamp),
                new DishTask(Branch),
                new DishTask(Dip, Beads, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Resist),
                new DishTask(Dip, Resist),
                new DishTask(Stamp),
                new DishTask(Dip, Stamp),
                new DishTask(Beads, Marble),
                new DishTask(Resist, Dip, Lift)
            },
            new DishTask[]
            {
                new DishTask(Dip),
                new DishTask(Branch, Beads),
                new DishTask(Beads),
                new DishTask(Dip, Branch),
                new DishTask(Dip, Beads, Align)
            },
            new DishTask[]
            {
                new DishTask(Dip),
                new DishTask(Beads, Dip, Bridge),
                new DishTask(Stamp),
                new DishTask(Marble, Dip),
                new DishTask(Dip, Marble, Twins),
                new DishTask(Beads),
                new DishTask(Dip, Dip, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Beads),
                new DishTask(Dip),
                new DishTask(Dip, Stamp),
                new DishTask(Dip, Dip, Lift)
            },
            new DishTask[]
            {
                new DishTask(Dip),
                new DishTask(Dip, Marble),
                new DishTask(Dip, Dip, Twins),
                new DishTask(Beads, Dip),
                new DishTask(Dip, Resist, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Drip),
                new DishTask(Beads),
                new DishTask(Drip, Stamp),
                new DishTask(Branch),
                new DishTask(Beads, Drip),
                new DishTask(Drip, Branch, Align)
            },
            new DishTask[]
            {
                new DishTask(Drip),
                new DishTask(Beads, Drip, Bridge),
                new DishTask(Dip),
                new DishTask(Drip, Marble),
                new DishTask(Dip, Drip, Inlay),
                new DishTask(Drip, Resist, Lift)
            },
            new DishTask[]
            {
                new DishTask(Beads),
                new DishTask(Drip, Branch),
                new DishTask(Drip),
                new DishTask(Branch, Stamp),
                new DishTask(Beads, Drip),
                new DishTask(Drip, Beads, Align)
            },
            new DishTask[]
            {
                new DishTask(Dip),
                new DishTask(Dip, Drip),
                new DishTask(Drip, Stamp),
                new DishTask(Drip, Dip, Twins)
            },
            new DishTask[]
            {
                new DishTask(Drip),
                new DishTask(Beads, Drip),
                new DishTask(Drip, Beads, Inlay),
                new DishTask(Beads),
                new DishTask(Dip, Marble),
                new DishTask(Drip, Drip, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Stamp),
                new DishTask(Drip, Branch),
                new DishTask(Drip, Marble, Align),
                new DishTask(Beads),
                new DishTask(Dip, Drip),
                new DishTask(Drip, Resist, Lift),
                new DishTask(Beads, Drip, Twins)
            },
            new DishTask[]
            {
                new DishTask(Branch),
                new DishTask(Drip, Stamp),
                new DishTask(Beads),
                new DishTask(Branch, Beads),
                new DishTask(Branch, Drip, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Drip),
                new DishTask(Drip, Dip),
                new DishTask(Dip, Drip, Bridge),
                new DishTask(Drip, Drip, Twins)
            },
            new DishTask[]
            {
                new DishTask(Etch),
                new DishTask(Etch, Stamp),
                new DishTask(Branch, Etch, Bridge),
                new DishTask(Branch),
                new DishTask(Dip, Etch),
                new DishTask(Etch, Branch, Align)
            },
            new DishTask[]
            {
                new DishTask(Etch),
                new DishTask(Resist, Etch),
                new DishTask(Etch, Dip, Twins),
                new DishTask(Beads),
                new DishTask(Etch, Marble),
                new DishTask(Dip, Etch, Lift),
                new DishTask(Etch, Etch, Align)
            },
            new DishTask[]
            {
                new DishTask(Etch),
                new DishTask(Etch, Beads),
                new DishTask(Dip),
                new DishTask(Dip, Etch),
                new DishTask(Etch, Marble, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Etch),
                new DishTask(Beads, Etch),
                new DishTask(Beads),
                new DishTask(Etch, Stamp),
                new DishTask(Dip, Marble),
                new DishTask(Etch, Beads, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Stamp),
                new DishTask(Etch),
                new DishTask(Beads, Branch),
                new DishTask(Branch),
                new DishTask(Etch, Branch, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Branch),
                new DishTask(Branch, Etch),
                new DishTask(Dip, Etch, Lift),
                new DishTask(Etch, Stamp),
                new DishTask(Etch, Branch, Twins),
                new DishTask(Marble, Etch),
                new DishTask(Etch, Resist, Align)
            },
            new DishTask[]
            {
                new DishTask(Stamp),
                new DishTask(Etch),
                new DishTask(Resist),
                new DishTask(Etch, Branch, Inlay),
                new DishTask(Branch, Etch, Twins)
            },
            new DishTask[]
            {
                new DishTask(Etch, Dip),
                new DishTask(Beads, Etch),
                new DishTask(Etch, Stamp),
                new DishTask(Etch, Etch, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Stamp),
                new DishTask(Branch, Stamp),
                new DishTask(Beads),
                new DishTask(Dip, Beads),
                new DishTask(Etch),
                new DishTask(Branch, Marble),
                new DishTask(Beads, Branch, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Etch),
                new DishTask(Beads, Dip),
                new DishTask(Dip, Etch, Bridge),
                new DishTask(Marble, Signature),
                new DishTask(Etch, Beads),
                new DishTask(Dip, Signature, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Beads),
                new DishTask(Dip, Beads),
                new DishTask(Stamp),
                new DishTask(Beads, Etch),
                new DishTask(Marble, Beads),
                new DishTask(Beads, Beads, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Dip),
                new DishTask(Beads, Dip, Twins),
                new DishTask(Stamp),
                new DishTask(Etch, Dip),
                new DishTask(Dip, Dip, Bridge),
                new DishTask(Beads),
                new DishTask(Dip, Beads, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Marble),
                new DishTask(Marble, Stamp),
                new DishTask(Dip, Marble, Twins),
                new DishTask(Marble, Marble, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Dip),
                new DishTask(Etch, Marble),
                new DishTask(Dip, Branch, Bridge),
                new DishTask(Branch, Stamp),
                new DishTask(Etch, Dip, Lift),
                new DishTask(Marble, Etch),
                new DishTask(Branch, Branch, Twins)
            },
            new DishTask[]
            {
                new DishTask(Stamp),
                new DishTask(Marble, Stamp),
                new DishTask(Beads, Marble, Lift)
            },
            new DishTask[]
            {
                new DishTask(Signature),
                new DishTask(Dip, Marble),
                new DishTask(Marble, Etch, Bridge),
                new DishTask(Etch),
                new DishTask(Beads, Dip),
                new DishTask(Signature, Marble, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Emboss),
                new DishTask(Branch, Emboss),
                new DishTask(Etch),
                new DishTask(Etch, Emboss),
                new DishTask(Stamp),
                new DishTask(Emboss, Beads),
                new DishTask(Branch, Emboss, Align)
            },
            new DishTask[]
            {
                new DishTask(Emboss),
                new DishTask(Beads, Emboss),
                new DishTask(Beads),
                new DishTask(Emboss, Stamp),
                new DishTask(Etch),
                new DishTask(Emboss, Beads, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Beads),
                new DishTask(Emboss, Beads, Twins),
                new DishTask(Emboss),
                new DishTask(Branch, Emboss),
                new DishTask(Beads, Branch, Bridge),
                new DishTask(Stamp),
                new DishTask(Emboss, Branch, Lift)
            },
            new DishTask[]
            {
                new DishTask(Emboss),
                new DishTask(Dip, Emboss),
                new DishTask(Etch, Emboss, Twins),
                new DishTask(Emboss, Marble, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Stamp),
                new DishTask(Emboss, Stamp),
                new DishTask(Emboss, Etch, Inlay),
                new DishTask(Emboss),
                new DishTask(Branch, Emboss),
                new DishTask(Beads),
                new DishTask(Emboss, Branch, Twins)
            },
            new DishTask[]
            {
                new DishTask(Branch),
                new DishTask(Emboss, Branch),
                new DishTask(Beads, Emboss, Align),
                new DishTask(Branch, Marble),
                new DishTask(Emboss, Branch, Lift),
                new DishTask(Branch, Emboss, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Branch),
                new DishTask(Emboss),
                new DishTask(Emboss, Stamp),
                new DishTask(Emboss, Branch, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Etch),
                new DishTask(Emboss, Etch),
                new DishTask(Etch, Emboss, Twins),
                new DishTask(Dip, Emboss),
                new DishTask(Emboss, Etch, Lift)
            },
            new DishTask[]
            {
                new DishTask(Mend),
                new DishTask(Etch, Mend),
                new DishTask(Mend, Beads),
                new DishTask(Dip, Mend),
                new DishTask(Mend, Mend, Align)
            },
            new DishTask[]
            {
                new DishTask(Mend),
                new DishTask(Etch, Mend, Bridge),
                new DishTask(Etch),
                new DishTask(Mend, Signature),
                new DishTask(Mend, Dip, Inlay),
                new DishTask(Beads),
                new DishTask(Mend, Etch, Twins)
            },
            new DishTask[]
            {
                new DishTask(Beads),
                new DishTask(Mend, Beads),
                new DishTask(Mend),
                new DishTask(Branch, Mend),
                new DishTask(Etch),
                new DishTask(Dip, Mend),
                new DishTask(Mend, Branch, Lift)
            },
            new DishTask[]
            {
                new DishTask(Mend),
                new DishTask(Marble, Mend),
                new DishTask(Mend, Marble, Align),
                new DishTask(Mend, Dip),
                new DishTask(Etch, Marble),
                new DishTask(Marble, Mend, Lift)
            },
            new DishTask[]
            {
                new DishTask(Signature),
                new DishTask(Mend, Signature),
                new DishTask(Mend, Beads, Bridge),
                new DishTask(Signature, Mend, Inlay),
                new DishTask(Mend, Mend, Twins)
            },
            new DishTask[]
            {
                new DishTask(Mend),
                new DishTask(Mend, Marble),
                new DishTask(Drip, Mend, Align),
                new DishTask(Beads, Mend),
                new DishTask(Dip, Marble, Bridge),
                new DishTask(Mend, Drip),
                new DishTask(Mend, Marble, Lift)
            },
            new DishTask[]
            {
                new DishTask(Etch),
                new DishTask(Etch, Mend),
                new DishTask(Mend),
                new DishTask(Etch, Stamp),
                new DishTask(Mend, Etch, Twins)
            },
            new DishTask[]
            {
                new DishTask(Stamp),
                new DishTask(Mend, Stamp),
                new DishTask(Branch, Mend, Inlay),
                new DishTask(Marble, Mend, Lift)
            },
            new DishTask[]
            {
                new DishTask(Mix),
                new DishTask(Dip),
                new DishTask(Mix, Dip),
                new DishTask(Beads),
                new DishTask(Mix, Dip, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Mix),
                new DishTask(Mix, Resist),
                new DishTask(Mix, Dip, Twins),
                new DishTask(Resist),
                new DishTask(Dip, Mix),
                new DishTask(Etch, Mix, Lift),
                new DishTask(Mix, Resist, Align)
            },
            new DishTask[]
            {
                new DishTask(Etch),
                new DishTask(Mix, Etch),
                new DishTask(Mix, Marble, Bridge),
                new DishTask(Mix),
                new DishTask(Signature, Dip),
                new DishTask(Stamp),
                new DishTask(Etch, Mix, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Mix),
                new DishTask(Mix, Beads),
                new DishTask(Dip, Mix),
                new DishTask(Mix, Etch),
                new DishTask(Mix, Branch, Lift)
            },
            new DishTask[]
            {
                new DishTask(Dip),
                new DishTask(Mix, Dip, Bridge),
                new DishTask(Mix),
                new DishTask(Mix, Stamp),
                new DishTask(Dip, Mix, Twins),
                new DishTask(Stamp),
                new DishTask(Mix, Marble, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Drip),
                new DishTask(Mix, Drip),
                new DishTask(Beads, Mix, Align),
                new DishTask(Mix, Marble),
                new DishTask(Etch, Mix, Bridge),
                new DishTask(Drip, Mix),
                new DishTask(Mix, Drip, Twins)
            },
            new DishTask[]
            {
                new DishTask(Mix),
                new DishTask(Emboss),
                new DishTask(Etch),
                new DishTask(Mix, Emboss, Twins),
                new DishTask(Emboss, Mix, Lift)
            },
            new DishTask[]
            {
                new DishTask(Mix, Stamp),
                new DishTask(Dip, Mix),
                new DishTask(Mix, Marble),
                new DishTask(Mix, Resist, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Shape),
                new DishTask(Shape, Shape, Twins),
                new DishTask(Dip),
                new DishTask(Mix, Shape),
                new DishTask(Dip, Shape, Bridge),
                new DishTask(Shape, Shape, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Shape),
                new DishTask(Beads, Shape),
                new DishTask(Beads),
                new DishTask(Shape, Branch),
                new DishTask(Stamp),
                new DishTask(Shape, Beads, Align)
            },
            new DishTask[]
            {
                new DishTask(Shape),
                new DishTask(Shape, Stamp),
                new DishTask(Shape, Branch, Bridge),
                new DishTask(Branch, Shape, Inlay),
                new DishTask(Shape, Shape, Twins)
            },
            new DishTask[]
            {
                new DishTask(Shape),
                new DishTask(Dip, Shape),
                new DishTask(Shape, Dip, Align),
                new DishTask(Branch),
                new DishTask(Shape, Beads),
                new DishTask(Beads, Shape, Lift),
                new DishTask(Shape, Shape, Twins)
            },
            new DishTask[]
            {
                new DishTask(Shape),
                new DishTask(Emboss, Shape),
                new DishTask(Emboss),
                new DishTask(Shape, Stamp),
                new DishTask(Mix),
                new DishTask(Dip, Shape),
                new DishTask(Shape, Emboss, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Shape),
                new DishTask(Shape, Drip),
                new DishTask(Shape, Shape, Twins),
                new DishTask(Mix, Shape),
                new DishTask(Drip, Shape, Bridge),
                new DishTask(Shape, Marble),
                new DishTask(Shape, Shape, Lift)
            },
            new DishTask[]
            {
                new DishTask(Shape),
                new DishTask(Shape, Etch),
                new DishTask(Etch, Shape, Align)
            },
            new DishTask[]
            {
                new DishTask(Shape),
                new DishTask(Beads),
                new DishTask(Shape, Beads),
                new DishTask(Shape, Shape, Twins),
                new DishTask(Dip, Shape),
                new DishTask(Beads, Shape, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Signature),
                new DishTask(Signature, Dip, Bridge),
                new DishTask(Branch),
                new DishTask(Branch, Signature),
                new DishTask(Etch, Signature, Inlay),
                new DishTask(Stamp),
                new DishTask(Signature, Marble, Lift)
            },
            new DishTask[]
            {
                new DishTask(Branch),
                new DishTask(Emboss, Stamp),
                new DishTask(Branch, Emboss, Twins),
                new DishTask(Signature),
                new DishTask(Signature, Stamp),
                new DishTask(Branch, Etch, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Shape),
                new DishTask(Dip, Shape),
                new DishTask(Shape, Shape, Twins),
                new DishTask(Beads),
                new DishTask(Mix, Resist),
                new DishTask(Shape, Resist, Lift),
                new DishTask(Beads, Shape, Bridge)
            },
            new DishTask[]
            {
                new DishTask(Marble),
                new DishTask(Etch, Marble),
                new DishTask(Dip, Etch, Bridge),
                new DishTask(Marble, Signature, Twins),
                new DishTask(Emboss, Marble, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Signature),
                new DishTask(Signature, Resist, Lift),
                new DishTask(Resist),
                new DishTask(Etch, Signature),
                new DishTask(Branch, Resist, Twins),
                new DishTask(Signature, Marble, Lift)
            },
            new DishTask[]
            {
                new DishTask(Signature),
                new DishTask(Branch, Signature),
                new DishTask(Signature, Marble, Align),
                new DishTask(Mix, Emboss),
                new DishTask(Signature, Mend, Bridge),
                new DishTask(Etch, Stamp),
                new DishTask(Signature, Branch, Inlay)
            },
            new DishTask[]
            {
                new DishTask(Signature),
                new DishTask(Signature, Stamp),
                new DishTask(Emboss),
                new DishTask(Beads, Signature),
                new DishTask(Signature, Emboss, Lift)
            },
            new DishTask[]
            {
                new DishTask(Stamp),
                new DishTask(Signature, Branch),
                new DishTask(Dip, Signature, Twins),
                new DishTask(Signature, Marble, Inlay)
            }
        };

        public int GetCount(int set)
        {
            return _sets[set].Length;
        }

        public DishTask GetTask(int set, int order)
        {
            return _sets[set][order];
        }

        public int FindFeaturedSet(StudioProfile profile)
        {
            int[] progress = profile.CompletedDishes;
            int next = profile.NextSet;

            if (progress[next] < GetCount(next) && profile.FindDraftIndex(next, progress[next]) >= 0)
            {
                return next;
            }

            int seen = 0;

            for (int set = 0; set < SetCount; set++)
            {
                for (int order = 0; order < progress[set]; order++)
                {
                    DishTask task = GetTask(set, order);
                    seen |= 1 << (int)task.First;
                    seen |= 1 << (int)task.Second;
                }
            }

            if (HasNewTechnique(next, progress[next], seen))
            {
                return next;
            }

            for (int set = 0; set < SetCount; set++)
            {
                if (HasNewTechnique(set, progress[set], seen))
                {
                    return set;
                }
            }

            if (progress[next] >= GetCount(next))
            {
                next = GetNext(progress, next);
            }

            if (progress[next] < GetCount(next))
            {
                return next;
            }

            return -1;
        }

        public int GetNext(int[] progress, int current)
        {
            if (current == 0 && progress[0] == 1 && progress[1] == 0)
            {
                return 1;
            }

            if (current == 1 && progress[1] == 1 && progress[0] == 1)
            {
                return 0;
            }

            if (progress[current] < GetCount(current))
            {
                return current;
            }

            for (int step = 1; step <= SetCount; step++)
            {
                int candidate = (current + step) % SetCount;

                if (candidate % PerCollection < MainSets && progress[candidate] < GetCount(candidate))
                {
                    return candidate;
                }
            }

            for (int step = 1; step <= SetCount; step++)
            {
                int candidate = (current + step) % SetCount;

                if (progress[candidate] < GetCount(candidate))
                {
                    return candidate;
                }
            }

            return (current + 1) % SetCount;
        }

        public void Normalize(ref StudioProfile profile)
        {
            if (profile.CompletedDishes == null || profile.CompletedDishes.Length != SetCount)
            {
                Array.Resize(ref profile.CompletedDishes, SetCount);
            }

            for (int set = 0; set < SetCount; set++)
            {
                profile.CompletedDishes[set] = Math.Clamp(profile.CompletedDishes[set], 0, GetCount(set));
            }

            if (profile.Drafts == null)
            {
                profile.Drafts = Array.Empty<DishDraft>();
            }

            profile.NextSet = Math.Clamp(profile.NextSet, 0, SetCount - 1);
            profile.Print = profile.Print.GetUsable();
        }

        private bool HasNewTechnique(int set, int order, int seen)
        {
            if (order >= GetCount(set))
            {
                return false;
            }

            DishTechnique technique = GetTask(set, order).First;
            return (seen & (1 << (int)technique)) == 0;
        }
    }
}

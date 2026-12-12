using System;
using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public class OrderBook
    {
        private readonly GlazeMotif[] _motifs =
        {
            GlazeMotif.Surf, GlazeMotif.Sunset, GlazeMotif.Shells, GlazeMotif.Pennants, GlazeMotif.Diamonds,
            GlazeMotif.Petals, GlazeMotif.Bubbles, GlazeMotif.Palms, GlazeMotif.Chevron, GlazeMotif.Stars,
            GlazeMotif.Fish, GlazeMotif.Hearts, GlazeMotif.Citrus, GlazeMotif.Cherries, GlazeMotif.Olives,
            GlazeMotif.Regatta, GlazeMotif.Fans, GlazeMotif.Pears, GlazeMotif.Dragonflies, GlazeMotif.Scales
        };

        private readonly VesselForm[] _forms =
        {
            VesselForm.Cup, VesselForm.Bowl, VesselForm.Vase, VesselForm.Tumbler, VesselForm.BudVase,
            VesselForm.Pitcher, VesselForm.Goblet, VesselForm.Jar, VesselForm.Amphora, VesselForm.Teapot,
            VesselForm.Coupe, VesselForm.Bottle
        };

        private readonly Pigment[] _pigments =
        {
            Pigment.Lilac, Pigment.Honey, Pigment.Jade, Pigment.Lagoon, Pigment.Coral, Pigment.Lemon,
            Pigment.Indigo, Pigment.Rose, Pigment.Mint, Pigment.Tangerine, Pigment.Sky, Pigment.Plum
        };

        public GlazeOrder Create(int index, int unlocked = 0)
        {
            return Create(index, false, unlocked);
        }

        public GlazeOrder CreateFree(int index)
        {
            return Create(index, true, 0);
        }

        public GlazeOrder CreateBonusPalette(GlazeOrder source, int unlocked)
        {
            if (source == null || unlocked < 1 || unlocked > OrderBonus.ExtraGlazes)
            {
                throw new ArgumentException("Expected a base order and at least one earned glaze.");
            }

            var palette = new Pigment[GlazeCanvas.ChannelCount];

            for (int i = 0; i < palette.Length; i++)
            {
                if (i < unlocked)
                {
                    palette[i] = OrderBonus.GetGlaze(i);
                }
                else
                {
                    palette[i] = source.GetPigment(i);
                }
            }

            return new GlazeOrder(source, palette);
        }

        public GlazeOrder CreateAlternate(GlazeOrder source)
        {
            var palette = new Pigment[GlazeCanvas.ChannelCount];
            int count = 0;

            foreach (Pigment pigment in _pigments)
            {
                bool isPresent = false;

                for (int channel = 0; channel < palette.Length; channel++)
                {
                    if (source.GetPigment(channel) == pigment)
                    {
                        isPresent = true;
                        break;
                    }
                }

                if (isPresent == false)
                {
                    palette[count++] = pigment;

                    if (count == palette.Length)
                    {
                        return new GlazeOrder(source, palette);
                    }
                }
            }

            throw new InvalidOperationException("The pigment collection needs two full palettes.");
        }

        private static int Next(ref uint state, int count)
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return (int)((state >> 8) % count);
        }

        private static int GetOpeningForm(GlazeMotif motif)
        {
            const int workshopForms = (int)VesselForm.Jar + 1;

            switch (motif)
            {
                case GlazeMotif.Olives:
                    return (int)VesselForm.Amphora;

                case GlazeMotif.Regatta:
                    return (int)VesselForm.Teapot;

                case GlazeMotif.Fans:
                    return (int)VesselForm.Coupe;

                case GlazeMotif.Pears:
                    return (int)VesselForm.Bottle;

                default:
                    return (int)motif % workshopForms;
            }
        }

        private GlazeOrder Create(int index, bool isFree, int unlocked)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (unlocked < 0 || unlocked > OrderBonus.ExtraGlazes)
            {
                throw new ArgumentOutOfRangeException(nameof(unlocked));
            }

            uint seed = unchecked((uint)index + 1u);
            int cycle = index / _motifs.Length;
            int motifIndex = (index % _motifs.Length + cycle * 3) % _motifs.Length;
            int formIndex = (GetOpeningForm(_motifs[motifIndex]) + cycle) % _forms.Length;

            if (isFree)
            {
                formIndex = index % _forms.Length;
            }

            var palette = new Pigment[GlazeCanvas.ChannelCount];
            var bag = new Pigment[_pigments.Length + unlocked];
            _pigments.CopyTo(bag, 0);

            for (int i = 0; i < unlocked; i++)
            {
                bag[_pigments.Length + i] = OrderBonus.GetGlaze(i);
            }

            for (int slot = 0; slot < palette.Length; slot++)
            {
                int choice = slot + Next(ref seed, bag.Length - slot);
                palette[slot] = bag[choice];
                bag[choice] = bag[slot];
            }

            if (index == 0)
            {
                palette = new[]
                {
                    Pigment.Lagoon, Pigment.Sky, Pigment.Coral, Pigment.Honey, Pigment.Lilac, Pigment.Jade
                };
            }

            int repeat = 4 + Next(ref seed, 3);

            if (index >= _motifs.Length)
            {
                repeat += Next(ref seed, 3);
            }

            bool isAlternating = index >= 5 && index % 3 != 1;

            if (isAlternating && repeat % 2 != 0)
            {
                repeat++;
            }

            float offset = Next(ref seed, 24) / 24f;
            return new GlazeOrder(_forms[formIndex], _motifs[motifIndex], palette, repeat, offset,
                StudioSession.CanvasWidth, StudioSession.CanvasHeight, isAlternating);
        }
    }
}

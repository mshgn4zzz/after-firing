using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public readonly struct StudioFrame
    {
        public StudioFrame(GlazeOrder order, StudioPhase phase, int orderIndex, int orderCount, int glazeIndex,
            float spin, float heat, GlazeResult result, bool isPainted, int completedCount)
        {
            Order = order;
            Phase = phase;
            OrderIndex = orderIndex;
            OrderCount = orderCount;
            GlazeIndex = glazeIndex;
            Spin01 = spin;
            Heat01 = heat;
            Result = result;
            IsPainted = isPainted;
            CompletedCount = completedCount;
        }

        public GlazeOrder Order { get; }
        public StudioPhase Phase { get; }
        public int OrderIndex { get; }
        public int OrderCount { get; }
        public int GlazeIndex { get; }
        public float Spin01 { get; }
        public float Heat01 { get; }
        public GlazeResult Result { get; }
        public bool IsPainted { get; }
        public int CompletedCount { get; }
    }
}

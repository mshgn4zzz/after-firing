namespace AfterFiring.Domain
{
    public readonly struct GlazeResult
    {
        public GlazeResult(int score, float coverage, float color, float precision, float runs)
        {
            Score = score;
            Coverage01 = coverage;
            Color01 = color;
            Precision01 = precision;
            Runs01 = runs;
        }

        public int Score { get; }
        public float Coverage01 { get; }
        public float Color01 { get; }
        public float Precision01 { get; }
        public float Runs01 { get; }
    }
}

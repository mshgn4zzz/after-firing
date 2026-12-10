namespace AfterFiring.Domain
{
    public readonly struct GlazeResult
    {
        public GlazeResult(int score, float band, float rim, float mix, float control, float runs)
        {
            Score = score;
            Band01 = band;
            Rim01 = rim;
            Mix01 = mix;
            Control01 = control;
            Runs01 = runs;
        }

        public int Score { get; }
        public float Band01 { get; }
        public float Rim01 { get; }
        public float Mix01 { get; }
        public float Control01 { get; }
        public float Runs01 { get; }
    }
}

namespace AfterFiring.Application
{
    public static class WheelSpeed
    {
        public const float StopThreshold = 0.002f;
        private const int Notches = 4;

        public static int GetNotch(float speed)
        {
            if (speed <= StopThreshold)
            {
                return -1;
            }

            return (int)(speed * Notches);
        }
    }
}

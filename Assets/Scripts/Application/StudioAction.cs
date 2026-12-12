namespace AfterFiring.Application
{
    public readonly struct StudioAction
    {
        public StudioAction(StudioCommand command, float value = 0f, float vertical = 0f)
        {
            Command = command;
            Value = value;
            Vertical = vertical;
        }

        public StudioCommand Command { get; }
        public float Value { get; }
        public float Vertical { get; }
    }
}

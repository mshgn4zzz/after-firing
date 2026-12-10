namespace AfterFiring.Application
{
    public readonly struct StudioAction
    {
        public StudioAction(StudioCommand command, float value = 0f)
        {
            Command = command;
            Value = value;
        }

        public StudioCommand Command { get; }
        public float Value { get; }
    }
}

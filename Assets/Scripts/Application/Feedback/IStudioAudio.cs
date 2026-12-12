namespace AfterFiring.Application
{
    public interface IStudioAudio : IStudioFeedback
    {
        public void SetWheelMotion(float speed, bool isWorking);
        public void SetBrushContact(bool isTouching);
    }
}

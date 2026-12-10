using AfterFiring.Domain;

namespace AfterFiring.Application
{
    public interface IStudioSurface : IStudioFeedback
    {
        public void SetUp(int width, int height);
        public void UpdateCoating(GlazeCanvas coating);
    }
}

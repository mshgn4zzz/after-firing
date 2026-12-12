using AfterFiring.Application;

namespace AfterFiring.Tests
{
    public class MemoryStudioProgress : IStudioProgress
    {
        public StudioProfile Profile { get; set; } = new StudioProfile(true);
        public int SaveCount { get; private set; }

        public StudioProfile Load()
        {
            return Profile;
        }

        public void Save(StudioProfile profile)
        {
            Profile = profile;
            SaveCount++;
        }
    }
}

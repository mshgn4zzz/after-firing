namespace AfterFiring.Application
{
    public interface IStudioProgress
    {
        public StudioProfile Load();
        public void Save(StudioProfile profile);
    }
}

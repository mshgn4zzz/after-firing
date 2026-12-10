using AfterFiring.Application;

namespace AfterFiring.Tests
{
    public class MemoryStudioProgress : IStudioProgress
    {
        public int AcceptedOrders { get; set; }
        public int SaveCount { get; private set; }

        public int LoadAcceptedOrders()
        {
            return AcceptedOrders;
        }

        public void SaveAcceptedOrders(int acceptedOrders)
        {
            AcceptedOrders = acceptedOrders;
            SaveCount++;
        }
    }
}

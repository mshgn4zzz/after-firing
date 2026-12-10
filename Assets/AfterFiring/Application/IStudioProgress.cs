namespace AfterFiring.Application
{
    public interface IStudioProgress
    {
        public int LoadAcceptedOrders();
        public void SaveAcceptedOrders(int acceptedOrders);
    }
}

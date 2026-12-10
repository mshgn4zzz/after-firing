using AfterFiring.Application;
using UnityEngine;

namespace AfterFiring.Infrastructure
{
    public class PlayerPrefsStudioProgress : IStudioProgress
    {
        public const string AcceptedOrdersKey = "AfterFiring.AcceptedOrders";

        public int LoadAcceptedOrders()
        {
            return PlayerPrefs.GetInt(AcceptedOrdersKey, 0);
        }

        public void SaveAcceptedOrders(int acceptedOrders)
        {
            PlayerPrefs.SetInt(AcceptedOrdersKey, acceptedOrders);
            PlayerPrefs.Save();
        }
    }
}

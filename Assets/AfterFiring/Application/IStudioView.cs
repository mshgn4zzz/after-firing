using System;

namespace AfterFiring.Application
{
    public interface IStudioView : IStudioFeedback
    {
        public event Action<StudioAction> Requested;
    }
}

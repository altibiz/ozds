using Ozds.Business.Observers.EventArgs;

namespace Ozds.Business.Observers.Abstractions;

public interface IAccountSubscriber
  : ISubscriber<IAccountPublisher, AccountEventArgs> { }

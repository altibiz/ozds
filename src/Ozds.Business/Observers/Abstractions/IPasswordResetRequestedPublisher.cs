using Ozds.Business.Observers.EventArgs;

namespace Ozds.Business.Observers.Abstractions;

public interface IPasswordResetRequestedPublisher
  : IPublisher<
    IPasswordResetRequestedSubscriber,
    PasswordResetRequestedEventArgs
  > { }

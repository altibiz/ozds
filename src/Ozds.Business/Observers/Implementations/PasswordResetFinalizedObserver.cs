using Ozds.Business.Observers.Abstractions;
using Ozds.Business.Observers.Base;
using Ozds.Business.Observers.EventArgs;

namespace Ozds.Business.Observers.Implementations;

public class PasswordResetFinalizedObserver
  : Observer<PasswordResetFinalizedEventArgs>,
    IPasswordResetFinalizedPublisher,
    IPasswordResetFinalizedSubscriber { }

namespace Ozds.Business.Observers.EventArgs;

public class JobsArchivalJobEventArgs : System.EventArgs
{
  public required JobsArchivalJobKind Kind { get; init; }
}

public enum JobsArchivalJobKind
{
  DailyMeasurementDeletion,
  DailyTokenCleanup,
}

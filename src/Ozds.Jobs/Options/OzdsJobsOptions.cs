using Microsoft.Extensions.Options;

namespace Ozds.Jobs.Options;

public class OzdsJobsOptions
{
  public string ConnectionString { get; set; } = default!;

  public bool MigrateOnStartup { get; set; } = false;

  public bool WithServices { get; set; } = true;

  public OzdsJobsArchivalOptions Archival { get; set; } = new();

  public OzdsJobsBillingOptions Billing { get; set; } = new();
}

public class OzdsJobsArchivalOptions
{
  public string DailyMeasurementDeletionCron { get; set; } = "0 0 0 * * ?"; // NOTE: on the first second of every day

  public string DailyTokenCleanupCron { get; set; } = "0 30 0 * * ?";
}

public class OzdsJobsBillingOptions
{
  public string MonthlyBillingCron { get; set; } = "0 0 12 15 * ?"; // NOTE: on the 15th of every month at noon
}

public class ConfigureOzdsJobsOptions(IConfiguration configuration)
  : IConfigureOptions<OzdsJobsOptions>
{
  public void Configure(OzdsJobsOptions options)
  {
    configuration.GetSection("Ozds:Jobs").Bind(options);
  }

  public static bool WithServices(IConfiguration configuration)
  {
    return configuration.GetValue<bool?>("Ozds:Jobs:WithServices") ?? true;
  }
}

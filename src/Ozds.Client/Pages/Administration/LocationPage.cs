using System.Globalization;
using Microsoft.AspNetCore.Components;
using Ozds.Business.Authorization;
using Ozds.Business.Models;
using Ozds.Business.Queries;
using Ozds.Client.Components.Models.Base;

namespace Ozds.Client.Pages;

public partial class LocationPage
  : OzdsIdentifiableModelPageComponentBase<LocationModel>
{
  private DateTime selectedMonth =
    // NOTE: just so something is there
    DateTimeOffset
      .Parse("2000-01-01T00:00:00Z", CultureInfo.InvariantCulture)
      .DateTime;

  private bool canReadReport;

  [Parameter]
  public string? Id { get; set; }

  [Inject]
  private ClockQueries ClockQueries { get; set; } = default!;

  [Inject]
  private TimeQueries TimeQueries { get; set; } = default!;

  protected override void OnInitialized()
  {
    var now = ClockQueries.Now();

    selectedMonth = TimeQueries.GetStartOfLastMonth(now).DateTime;
  }

  private async Task<LocationModel?> OnLoadAsync()
  {
    if (Id is null)
    {
      return null;
    }

    var queries = ScopedServices.GetRequiredService<LocationQueries>();

    var location = await queries.ReadAccessibleById(Id, CancellationToken);

    if (location is not null)
    {
      var resourceAccess = ScopedServices.GetRequiredService<ResourceAccess>();

      canReadReport = await resourceAccess.CanReadLocationReport(
        location.Id,
        CancellationToken
      );
    }

    return location;
  }
}

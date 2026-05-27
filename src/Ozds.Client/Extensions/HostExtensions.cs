using Altibiz.DependencyInjection.Extensions;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor.Services;
using Ozds.Client.Authentication;
using Ozds.Client.Components.Models;
using Ozds.Client.Components.Models.Abstractions;
using Ozds.Client.Services;

namespace Ozds.Client.Extensions;

public static class HostExtensions
{
  public static IHostApplicationBuilder AddOzdsClient(
    this IHostApplicationBuilder builder
  )
  {
    builder.AddModels();
    builder.AddBlazor();
    builder.AddLocalStorage();
    builder.AddUi();
    builder.AddLocalServices();
    return builder;
  }

  private static IHostApplicationBuilder AddModels(
    this IHostApplicationBuilder builder
  )
  {
    builder.Services.AddScopedAssignableTo(typeof(IModelComponentProvider));
    builder.Services.AddScopedAssignableTo(typeof(IModelPageComponentProvider));
    builder.Services.AddScoped<ModelComponentProvider>();

    return builder;
  }

  private static IHostApplicationBuilder AddBlazor(
    this IHostApplicationBuilder builder
  )
  {
    builder.Services.AddRazorComponents().AddInteractiveServerComponents();

    builder
      .Services.AddServerSideBlazor()
      .AddCircuitOptions(options =>
      {
        if (builder.Environment.IsDevelopment())
        {
          options.DetailedErrors = true;
        }
      })
      .AddHubOptions(options =>
      {
        if (builder.Environment.IsDevelopment())
        {
          options.EnableDetailedErrors = true;
        }
      });

    builder.Services.AddCascadingAuthenticationState();
    builder.Services.AddScoped<
      AuthenticationStateProvider,
      OzdsRevalidatingAuthenticationStateProvider
    >();

    return builder;
  }

  private static IHostApplicationBuilder AddUi(
    this IHostApplicationBuilder builder
  )
  {
    builder.Services.AddMudServices();

    return builder;
  }

  private static IHostApplicationBuilder AddLocalStorage(
    this IHostApplicationBuilder builder
  )
  {
    builder.Services.AddBlazoredLocalStorage();

    return builder;
  }

  private static IHostApplicationBuilder AddLocalServices(
     this IHostApplicationBuilder builder
    )
  {
    builder.Services.AddScoped<ClipboardService>();
    return builder;
  }
}

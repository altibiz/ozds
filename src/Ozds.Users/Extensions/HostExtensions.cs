using Altibiz.DependencyInjection.Extensions;
using Microsoft.AspNetCore.Identity;
using Ozds.Data.Context;
using Ozds.Data.Entities;
using Ozds.Users.Authentication;
using Ozds.Users.Mutations.Abstractions;
using Ozds.Users.Options;
using Ozds.Users.Queries.Abstractions;
using Ozds.Users.Testing;

namespace Ozds.Users.Extensions;

public static class HostExtensions
{
  public static readonly string AuthenticationScheme =
    IdentityConstants.ApplicationScheme;

  public static IHostApplicationBuilder AddOzdsUsers(
    this IHostApplicationBuilder builder
  )
  {
    builder.AddOptions();
    builder.AddHttp();
    builder.AddIdentityServices();
    builder.AddQueries();
    builder.AddMutations();

    if (ConfigureOzdsUsersOptions.WithAuth(builder.Configuration))
    {
      builder.AddAuthenticationSchemes();
    }

    return builder;
  }

  private static IHostApplicationBuilder AddOptions(
    this IHostApplicationBuilder builder
  )
  {
    builder.Services.ConfigureOptions<ConfigureOzdsUsersOptions>();
    return builder;
  }

  private static IHostApplicationBuilder AddQueries(
    this IHostApplicationBuilder builder
  )
  {
    builder.Services.AddScopedAssignableTo(typeof(IQueries));
    return builder;
  }

  private static IHostApplicationBuilder AddMutations(
    this IHostApplicationBuilder builder
  )
  {
    builder.Services.AddScopedAssignableTo(typeof(IMutations));
    return builder;
  }

  private static IHostApplicationBuilder AddHttp(
    this IHostApplicationBuilder builder
  )
  {
    builder.Services.AddHttpContextAccessor();
    return builder;
  }

  private static IHostApplicationBuilder AddIdentityServices(
    this IHostApplicationBuilder builder
  )
  {
    builder
      .Services.AddAuthentication(options =>
      {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
      })
      .AddIdentityCookies();

    builder
      .Services.AddIdentityCore<OzdsAccount>(options =>
      {
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequiredLength = 8;
        options.Password.RequiredUniqueChars = 1;

        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;

        options.User.RequireUniqueEmail = true;

        options.SignIn.RequireConfirmedEmail = false;
        options.SignIn.RequireConfirmedAccount = false;
      })
      .AddEntityFrameworkStores<DataDbContext>()
      .AddSignInManager()
      .AddDefaultTokenProviders()
      .AddClaimsPrincipalFactory<OzdsClaimsPrincipalFactory>();

    builder.Services.Configure<SecurityStampValidatorOptions>(options =>
      options.ValidationInterval = TimeSpan.FromMinutes(5)
    );

    // NOTE: system principal for background tasks and jobs (reactors...)
    builder.Services.AddScoped<PrincipalOverride>();

    builder.Services.AddScoped<TokenIssuer>();
    builder.Services.AddScoped<TokenValidator>();

    return builder;
  }

  private static IHostApplicationBuilder AddAuthenticationSchemes(
    this IHostApplicationBuilder builder
  )
  {
    builder.Services.ConfigureApplicationCookie(options =>
    {
      options.Cookie.Name = ".Ozds.Auth";
      options.Cookie.HttpOnly = true;
      options.Cookie.SameSite = SameSiteMode.Lax;
      options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;

      options.ExpireTimeSpan = TimeSpan.FromDays(7);
      options.SlidingExpiration = true;

      options.LoginPath = "/app/auth/login";
      options.LogoutPath = "/app/auth/logout";
      options.AccessDeniedPath = "/app/auth/access-denied";

      options.Events.OnRedirectToLogin = context =>
      {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
          context.Response.StatusCode = StatusCodes.Status401Unauthorized;
          return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
      };
    });

    builder.Services.AddAuthorization();

    var configuration = builder.Configuration;

    if (
      ConfigureOzdsUsersOptions.Microsoft(configuration) is
      { } microsoftOAuthConfig
    )
    {
      builder
        .Services.AddAuthentication()
        .AddMicrosoftAccount(options =>
        {
          options.ClientId = microsoftOAuthConfig.ClientId;
          options.ClientSecret = microsoftOAuthConfig.ClientSecret;

          if (builder.Environment.IsDevelopment())
          {
            options.CorrelationCookie.SecurePolicy =
              CookieSecurePolicy.SameAsRequest;
            options.CorrelationCookie.SameSite = SameSiteMode.Lax;
          }
        });
    }

    if (builder.Environment.IsDevelopment())
    {
      builder
        .Services.AddAuthentication()
        .AddScheme<StubExternalOptions, StubExternalHandler>(
          StubExternalHandler.SchemeName,
          displayName: "Stub provider",
          configureOptions: options =>
            configuration
              .GetSection("Ozds:Users:Authentication:Stub")
              .Bind(options)
        );
    }

    return builder;
  }
}

using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;
using System.IdentityModel.Tokens.Jwt;

namespace SuggestionAppUI;

public static class RegisterServices
{
   public static void ConfigureServices(this WebApplicationBuilder builder)
   {
      JwtSecurityTokenHandler.DefaultMapInboundClaims = false;

      // Add services to the container.
      builder.Services.AddRazorPages();
      builder.Services.AddServerSideBlazor()
         .AddMicrosoftIdentityConsentHandler();

      builder.Services.AddControllersWithViews()
         .AddMicrosoftIdentityUI();

      builder.Services.AddMemoryCache();

      builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
          .AddMicrosoftIdentityWebApp(opts =>
          {
             builder.Configuration.Bind("AzureAd", opts);
          });

      builder.Services.AddAuthorization(opts =>
      {
         opts.AddPolicy("RequireAdmin", builder =>
         {
            builder.RequireClaim("jobTitle", "Admin");
         });
      });

      builder.Services.AddSingleton<IDbConnection, DbConnection>();
      builder.Services.AddSingleton<ICategoryData, MongoCategoryData>();
      builder.Services.AddSingleton<IStatusData, MongoStatusData>();
      builder.Services.AddSingleton<IUserData, MongoUserData>();
      builder.Services.AddSingleton<ISuggestionData, MongoSuggestionData>();

      builder.Services.Configure<ForwardedHeadersOptions>(options =>
      {
         options.ForwardedHeaders =
             ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
         options.KnownNetworks.Clear();
         options.KnownProxies.Clear();
      });
   }
}

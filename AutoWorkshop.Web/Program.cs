using System.Globalization;
using AutoWorkshop.Web;
using AutoWorkshop.Web.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

// Magyar kultúra beállítása, hogy a munkaórák mindig vesszővel jelenjenek meg (pl. 2,16 óra)
CultureInfo hungarianCulture = CultureInfo.GetCultureInfo("hu-HU");
CultureInfo.DefaultThreadCurrentCulture = hungarianCulture;
CultureInfo.DefaultThreadCurrentUICulture = hungarianCulture;

WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Az API címe a wwwroot/appsettings.json-ból jön
string apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5150/";

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped(_ => new HttpClient
{
    BaseAddress = new Uri(apiBaseUrl)
});

builder.Services.AddScoped<IWorkshopApiClient, WorkshopApiClient>();

await builder.Build().RunAsync();

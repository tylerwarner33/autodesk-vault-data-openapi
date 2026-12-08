using VaultDataApi.Client;
using ViewerIntegration;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddVaultApiClient(builder.Configuration.GetSection(VaultOptions.SectionName));
builder.Services.AddProblemDetails();

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapVaultEndpoints();

app.Run();

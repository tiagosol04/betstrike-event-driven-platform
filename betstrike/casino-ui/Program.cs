using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

// Persistir as chaves de Data Protection num volume Docker (/app/dpkeys).
// Sobrevive a recreates do container — tokens antiforgery permanecem válidos
// mesmo que o container seja recriado, enquanto o volume existir.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo("/app/dpkeys"))
    .SetApplicationName("BetStrike.CasinoUi");

builder.Services.AddRazorPages();

builder.Services.AddHttpClient("BetStrikeApi", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["BetStrikeApi:BaseUrl"]!);
    client.Timeout     = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error");

app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();
app.Run();

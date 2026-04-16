using GestorApostas.Infrastructure.Extensions;

var builder = WebApplication.CreateBuilder(args);

// === Registar Controllers ===
builder.Services.AddControllers();

// === Registar OpenAPI/Swagger ===
builder.Services.AddOpenApi();

// === Registar todos os serviços da aplicação (Services + Repositories + DbFactory) ===
// Este método de extensão regista tudo de uma vez — ver ServiceCollectionExtensions.cs
builder.Services.AddGestorApostasServices();

var app = builder.Build();

// === Pipeline HTTP ===
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

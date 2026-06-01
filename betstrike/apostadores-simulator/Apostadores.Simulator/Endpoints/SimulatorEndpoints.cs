using Apostadores.Simulator.Services;

namespace Apostadores.Simulator.Endpoints;

public static class SimulatorEndpoints
{
    public static WebApplication MapSimulatorEndpoints(this WebApplication app)
    {
        app.MapGet("/health", () => Results.Ok(new
        {
            status = "healthy",
            service = "apostadores-simulator",
            timestamp = DateTime.UtcNow
        }));

        app.MapGet("/", () =>
            Results.Content(
                SimulatorPage.Html,
                "text/html"));

        app.MapPost("/api/simulador/simular", (
            SimularApostasRequest request,
            SimulationControl control) =>
        {
            if (request.Quantidade <= 0)
            {
                return Results.BadRequest(new
                {
                    mensagem = "A quantidade deve ser maior que zero."
                });
            }

            if (request.Quantidade > 1000)
            {
                return Results.BadRequest(new
                {
                    mensagem = "Por segurança, o máximo por pedido é 1000 apostas."
                });
            }

            control.PedirSimulacao(request.Quantidade);

            return Results.Ok(new
            {
                mensagem = "Pedido de simulação recebido.",
                quantidade = request.Quantidade,
                status = control.ObterStatus()
            });
        });

        app.MapGet("/api/simulador/status", (
            SimulationControl control) =>
        {
            return Results.Ok(control.ObterStatus());
        });

        return app;
    }
}

public sealed record SimularApostasRequest(int Quantidade);
using GestorApostas.Domain.Exceptions;
using gestor_apostas.Dtos.Common;
using System.Text.Json;

namespace gestor_apostas.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;

        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (NotFoundException ex)
            {
                await EscreverErro(context, 404, ex.Message);
            }
            catch (ConflictException ex)
            {
                await EscreverErro(context, 409, ex.Message);
            }
            catch (BusinessRuleException ex)
            {
                await EscreverErro(context, 422, ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro interno não esperado.");
                await EscreverErro(context, 500, "Erro interno do servidor.");
            }
        }

        private static async Task EscreverErro(HttpContext context, int statusCode, string mensagem)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = statusCode;

            var erro = new ErrorResponse(statusCode, mensagem);
            var json = JsonSerializer.Serialize(erro, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await context.Response.WriteAsync(json);
        }
    }
}
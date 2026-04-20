using GestorApostas.Application.Services.UtilizadorService;
using GestorApostas.Domain.Exceptions;
using GestorApostas.Infrastructure.Metrics;
using gestor_apostas.Dtos.Common;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace gestor_apostas.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PagamentosController : ControllerBase
    {
        private readonly IUtilizadorService _utilizadorService;

        public PagamentosController(IUtilizadorService utilizadorService)
        {
            _utilizadorService = utilizadorService;
        }

        /// <summary>
        /// POST /api/pagamentos/deposito
        /// Deposita dinheiro fictício na conta de um utilizador.
        /// Útil para testes de integração do fluxo completo de apostas.
        /// </summary>
        [HttpPost("deposito")]
        public async Task<IActionResult> Depositar([FromBody] DepositoRequest request)
        {
            try
            {
                await _utilizadorService.DepositarAsync(request.UtilizadorId, request.Valor);

                var saldo = await _utilizadorService.ObterSaldoAsync(request.UtilizadorId);

                // Métricas de negócio
                BetStrikeMetrics.DepositosRealizados.Inc();
                BetStrikeMetrics.DepositosValorTotal.Inc((double)request.Valor);

                return Ok(new
                {
                    Mensagem = $"Depósito de {request.Valor:F2}€ efetuado com sucesso.",
                    UtilizadorId = request.UtilizadorId,
                    NovoSaldo = saldo
                });
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
            catch (BusinessRuleException ex) { return UnprocessableEntity(new ErrorResponse(422, ex.Message)); }
        }

        /// <summary>
        /// GET /api/pagamentos/saldo/{utilizadorId}
        /// Consulta o saldo atual de um utilizador.
        /// </summary>
        [HttpGet("saldo/{utilizadorId}")]
        public async Task<IActionResult> ConsultarSaldo(int utilizadorId)
        {
            try
            {
                var saldo = await _utilizadorService.ObterSaldoAsync(utilizadorId);
                return Ok(new { UtilizadorId = utilizadorId, SaldoAtual = saldo });
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
        }
    }

    public class DepositoRequest
    {
        [Required] public int UtilizadorId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "O valor deve ser maior que zero.")]
        public decimal Valor { get; set; }
    }
}
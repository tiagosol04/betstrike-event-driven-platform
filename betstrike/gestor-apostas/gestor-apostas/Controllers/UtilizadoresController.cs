using GestorApostas.Domain.Exceptions;
using GestorApostas.Infrastructure.Metrics;
using gestor_apostas.Dtos.Common;
using gestor_apostas.Dtos.Utilizadores;
using Microsoft.AspNetCore.Mvc;
using GestorApostas.Application.Services.UtilizadorService;

namespace gestor_apostas.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UtilizadoresController : ControllerBase
    {
        private readonly IUtilizadorService _utilizadorService;

        public UtilizadoresController(IUtilizadorService utilizadorService)
        {
            _utilizadorService = utilizadorService;
        }

        /// <summary>
        /// POST /api/utilizadores
        /// Cria um novo utilizador. Operação atómica:
        /// cria na BD Apostas + saldo inicial 50€ na BD Pagamentos.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] CriarUtilizadorRequest request)
        {
            try
            {
                var id = await _utilizadorService.CriarAsync(request.Nome, request.Email);

                // Métrica de negócio
                BetStrikeMetrics.UtilizadoresCriados.Inc();

                return CreatedAtAction(nameof(ObterPorId), new { id },
                    new CriadoResponse(id, "Utilizador criado com sucesso. Saldo inicial: 50.00€"));
            }
            catch (BusinessRuleException ex) { return UnprocessableEntity(new ErrorResponse(422, ex.Message)); }
            catch (ConflictException ex) { return Conflict(new ErrorResponse(409, ex.Message)); }
        }

        /// <summary>
        /// GET /api/utilizadores/{id}
        /// Devolve dados do utilizador incluindo saldo atual.
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> ObterPorId(int id)
        {
            try
            {
                var utilizador = await _utilizadorService.ObterPorIdAsync(id);

                var response = new UtilizadorResponse
                {
                    Id = utilizador.Id,
                    Nome = utilizador.Nome,
                    Email = utilizador.Email,
                    DataRegisto = utilizador.DataRegisto,
                    SaldoAtual = utilizador.SaldoAtual
                };

                return Ok(response);
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
        }
    }
}
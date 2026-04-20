using GestorApostas.Domain.Exceptions;
using GestorApostas.Infrastructure.Metrics;
using gestor_apostas.Dtos.Common;
using gestor_apostas.Dtos.Resultados;
using Microsoft.AspNetCore.Mvc;
using GestorApostas.Application.Services.ResultadoService;

namespace gestor_apostas.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ResultadosController : ControllerBase
    {
        private readonly IResultadoService _resultadoService;

        public ResultadosController(IResultadoService resultadoService)
        {
            _resultadoService = resultadoService;
        }

        /// <summary>
        /// POST /api/resultados
        /// Insere o resultado final de um jogo. Só permitido uma vez e apenas para jogos Finalizados.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] CriarResultadoRequest request)
        {
            try
            {
                var id = await _resultadoService.InserirResultadoAsync(
                    request.CodigoJogo, request.GolosCasa, request.GolosFora);

                // Métrica de negócio
                BetStrikeMetrics.ResultadosInseridos.Inc();

                return CreatedAtAction(nameof(ObterPorCodigoJogo),
                    new { codigoJogo = request.CodigoJogo },
                    new CriadoResponse(id, $"Resultado do jogo '{request.CodigoJogo}' inserido com sucesso."));
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
            catch (ConflictException ex) { return Conflict(new ErrorResponse(409, ex.Message)); }
            catch (BusinessRuleException ex) { return UnprocessableEntity(new ErrorResponse(422, ex.Message)); }
        }

        /// <summary>
        /// GET /api/resultados/{codigoJogo}
        /// Devolve o resultado de um jogo específico.
        /// </summary>
        [HttpGet("{codigoJogo}")]
        public async Task<IActionResult> ObterPorCodigoJogo(string codigoJogo)
        {
            try
            {
                var resultado = await _resultadoService.ObterPorCodigoJogoAsync(codigoJogo);

                var response = new ResultadoResponse
                {
                    Id = resultado.Id,
                    JogoId = resultado.JogoId,
                    CodigoJogo = codigoJogo,
                    GolosCasa = resultado.GolosCasa,
                    GolosFora = resultado.GolosFora,
                    UltimaAtualizacao = resultado.UltimaAtualizacao
                };

                return Ok(response);
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
        }
    }
}
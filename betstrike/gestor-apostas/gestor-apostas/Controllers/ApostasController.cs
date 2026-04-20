using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Exceptions;
using GestorApostas.Infrastructure.Metrics;
using gestor_apostas.Dtos.Apostas;
using gestor_apostas.Dtos.Common;
using Microsoft.AspNetCore.Mvc;
using GestorApostas.Application.Services.ApostaService;
using GestorApostas.Application.Services.JogoService;

namespace gestor_apostas.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ApostasController : ControllerBase
    {
        private readonly IApostaService _apostaService;
        private readonly IJogoService _jogoService;

        public ApostasController(IApostaService apostaService, IJogoService jogoService)
        {
            _apostaService = apostaService;
            _jogoService = jogoService;
        }

        /// <summary>
        /// POST /api/apostas
        /// Regista uma nova aposta. Valida jogo, tipo, valor, odd e saldo.
        /// Debita imediatamente o saldo do utilizador.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] CriarApostaRequest request)
        {
            try
            {
                // Resolver o JogoId a partir do CodigoJogo
                var jogo = await _jogoService.ObterPorCodigoAsync(request.CodigoJogo);

                var aposta = new Aposta
                {
                    JogoId = jogo.Id,
                    CodigoJogo = jogo.CodigoJogo,
                    UtilizadorId = request.UtilizadorId,
                    TipoAposta = request.TipoAposta.ToUpper(),
                    ValorApostado = request.ValorApostado,
                    OddMomento = request.OddMomento
                };

                var id = await _apostaService.RegistarApostaAsync(aposta);

                // Métricas de negócio
                BetStrikeMetrics.ApostasRegistadas.WithLabels(aposta.TipoAposta).Inc();
                BetStrikeMetrics.ApostasValorTotal.WithLabels(aposta.TipoAposta).Inc((double)aposta.ValorApostado);

                return CreatedAtAction(
                    nameof(ObterPorId),
                    new { id },
                    new CriadoResponse(id, "Aposta registada com sucesso."));
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
            catch (BusinessRuleException ex) { return UnprocessableEntity(new ErrorResponse(422, ex.Message)); }
        }

        /// <summary>
        /// PUT /api/apostas/{id}/cancelar
        /// Cancela uma aposta pendente. Só permitido se jogo ainda está Agendado.
        /// Devolve o valor apostado ao saldo do utilizador.
        /// </summary>
        [HttpPut("{id}/cancelar")]
        public async Task<IActionResult> Cancelar(int id)
        {
            try
            {
                await _apostaService.CancelarApostaAsync(id);

                // Métrica de negócio
                BetStrikeMetrics.ApostasCanceladas.Inc();

                return Ok(new { Mensagem = $"Aposta #{id} cancelada com sucesso. Valor devolvido ao saldo." });
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
            catch (BusinessRuleException ex) { return UnprocessableEntity(new ErrorResponse(422, ex.Message)); }
        }

        /// <summary>
        /// GET /api/apostas?utilizadorId=1&amp;codigoJogo=FUT-2025-0101&amp;estado=1
        /// Lista apostas com filtros opcionais.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Listar(
            [FromQuery] int? utilizadorId,
            [FromQuery] string? codigoJogo,
            [FromQuery] int? estado,
            [FromQuery] DateTime? dataInicio,
            [FromQuery] DateTime? dataFim)
        {
            var estadoEnum = estado.HasValue ? (EstadoAposta?)estado.Value : null;
            var apostas = await _apostaService.ListarAsync(utilizadorId, codigoJogo, estadoEnum, dataInicio, dataFim);

            var response = apostas.Select(a => new ApostaResponse
            {
                Id = a.Id,
                JogoId = a.JogoId,
                CodigoJogo = a.CodigoJogo,
                UtilizadorId = a.UtilizadorId,
                TipoAposta = a.TipoAposta,
                ValorApostado = a.ValorApostado,
                OddMomento = a.OddMomento,
                EstadoAposta = (int)a.EstadoAposta,
                EstadoApostaDescricao = a.EstadoAposta.ToString(),
                DataHora = a.DataHora,
                PremioPotencial = a.PremioPotencial
            });

            return Ok(response);
        }

        /// <summary>
        /// GET /api/apostas/{id}
        /// Devolve os detalhes de uma aposta específica, incluindo prémio potencial.
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> ObterPorId(int id)
        {
            try
            {
                var a = await _apostaService.ObterPorIdAsync(id);

                var response = new ApostaResponse
                {
                    Id = a.Id,
                    JogoId = a.JogoId,
                    CodigoJogo = a.CodigoJogo,
                    UtilizadorId = a.UtilizadorId,
                    TipoAposta = a.TipoAposta,
                    ValorApostado = a.ValorApostado,
                    OddMomento = a.OddMomento,
                    EstadoAposta = (int)a.EstadoAposta,
                    EstadoApostaDescricao = a.EstadoAposta.ToString(),
                    DataHora = a.DataHora,
                    PremioPotencial = a.PremioPotencial
                };

                return Ok(response);
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
        }
    }
}
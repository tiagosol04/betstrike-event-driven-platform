using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Exceptions;
using GestorApostas.Infrastructure.Metrics;
using gestor_apostas.Dtos.Common;
using gestor_apostas.Dtos.Jogos;
using gestor_apostas.Dtos.Odds;
using Microsoft.AspNetCore.Mvc;
using GestorApostas.Application.Services.JogoService;
using GestorApostas.Application.Services.OddsService;

namespace gestor_apostas.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class JogosController : ControllerBase
    {
        private readonly IJogoService  _jogoService;
        private readonly IOddsService  _oddsService;

        public JogosController(IJogoService jogoService, IOddsService oddsService)
        {
            _jogoService = jogoService;
            _oddsService = oddsService;
        }

        /// <summary>
        /// POST /api/jogos
        /// Insere um novo jogo recebido da Plataforma de Resultados.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] CriarJogoRequest request)
        {
            try
            {
                var jogo = new Jogo
                {
                    CodigoJogo = request.CodigoJogo,
                    DataHora = request.DataHora,
                    EquipaCasa = request.EquipaCasa,
                    EquipaFora = request.EquipaFora,
                    Competicao = request.Competicao,
                    Estado = EstadoJogo.Agendado
                };

                var id = await _jogoService.InserirJogoAsync(jogo);

                // Métrica de negócio
                BetStrikeMetrics.JogosInseridos.Inc();

                return CreatedAtAction(nameof(ObterPorCodigo), new { codigoJogo = request.CodigoJogo },
                    new CriadoResponse(id, $"Jogo '{request.CodigoJogo}' criado com sucesso."));
            }
            catch (ConflictException ex) { return Conflict(new ErrorResponse(409, ex.Message)); }
            catch (BusinessRuleException ex) { return UnprocessableEntity(new ErrorResponse(422, ex.Message)); }
        }

        /// <summary>
        /// PUT /api/jogos/{codigoJogo}
        /// Atualiza estado e/ou marcador de um jogo.
        /// Quando transita para Finalizado, resolve automaticamente apostas pendentes.
        /// </summary>
        [HttpPut("{codigoJogo}")]
        public async Task<IActionResult> Atualizar(string codigoJogo, [FromBody] AtualizarJogoRequest request)
        {
            try
            {
                var novoEstado = (EstadoJogo)request.Estado;
                await _jogoService.AtualizarEstadoResultadoAsync(codigoJogo, novoEstado, request.GolosCasa, request.GolosFora);

                // Métrica de negócio
                BetStrikeMetrics.JogosAtualizados.WithLabels(novoEstado.ToString()).Inc();

                return Ok(new { Mensagem = $"Jogo '{codigoJogo}' atualizado com sucesso." });
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
            catch (BusinessRuleException ex) { return UnprocessableEntity(new ErrorResponse(422, ex.Message)); }
        }

        /// <summary>
        /// GET /api/jogos?data=2025-01-15&amp;estado=1&amp;competicao=Primeira Liga
        /// Lista jogos com filtros opcionais.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Listar(
            [FromQuery] DateTime? data,
            [FromQuery] int? estado,
            [FromQuery] string? competicao)
        {
            var estadoEnum = estado.HasValue ? (EstadoJogo?)estado.Value : null;
            var jogos = await _jogoService.ListarAsync(data, estadoEnum, competicao);

            var response = jogos.Select(j => new JogoResponse
            {
                Id = j.Id,
                CodigoJogo = j.CodigoJogo,
                DataHora = j.DataHora,
                EquipaCasa = j.EquipaCasa,
                EquipaFora = j.EquipaFora,
                Competicao = j.Competicao,
                Estado = (int)j.Estado,
                EstadoDescricao = j.Estado.ToString()
            });

            return Ok(response);
        }

        /// <summary>
        /// GET /api/jogos/{codigoJogo}
        /// Devolve dados completos de um jogo, incluindo nº apostas e volume apostado.
        /// </summary>
        [HttpGet("{codigoJogo}")]
        public async Task<IActionResult> ObterPorCodigo(string codigoJogo)
        {
            try
            {
                var jogo = await _jogoService.ObterPorCodigoAsync(codigoJogo);

                var response = new JogoDetalheResponse
                {
                    Id = jogo.Id,
                    CodigoJogo = jogo.CodigoJogo,
                    DataHora = jogo.DataHora,
                    EquipaCasa = jogo.EquipaCasa,
                    EquipaFora = jogo.EquipaFora,
                    Competicao = jogo.Competicao,
                    Estado = (int)jogo.Estado,
                    EstadoDescricao = jogo.Estado.ToString(),
                    NumeroApostasPendentes = jogo.NumeroApostasPendentes ?? 0,
                    VolumeTotalApostado = jogo.VolumeTotalApostado ?? 0
                };

                return Ok(response);
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
        }

        /// <summary>
        /// GET /api/jogos/{codigoJogo}/odds
        /// Devolve as odds de vitória casa, empate e vitória fora para um jogo.
        /// As odds são determinísticas: a mesma chamada devolve sempre os mesmos valores.
        /// </summary>
        [HttpGet("{codigoJogo}/odds")]
        public async Task<IActionResult> ObterOdds(string codigoJogo)
        {
            var odds = await _oddsService.ObterOddsAsync(codigoJogo);
            if (odds is null)
                return NotFound(new ErrorResponse(404, "Jogo não encontrado."));

            return Ok(new OddsResponse
            {
                CodigoJogo = odds.CodigoJogo,
                OddCasa    = odds.OddCasa,
                OddEmpate  = odds.OddEmpate,
                OddFora    = odds.OddFora
            });
        }

        /// <summary>
        /// DELETE /api/jogos/{codigoJogo}
        /// Remove um jogo. Só permitido se Agendado e sem apostas associadas.
        /// </summary>
        [HttpDelete("{codigoJogo}")]
        public async Task<IActionResult> Remover(string codigoJogo)
        {
            try
            {
                await _jogoService.RemoverAsync(codigoJogo);

                // Métrica de negócio
                BetStrikeMetrics.JogosRemovidos.Inc();

                return Ok(new { Mensagem = $"Jogo '{codigoJogo}' removido com sucesso." });
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
            catch (BusinessRuleException ex) { return UnprocessableEntity(new ErrorResponse(422, ex.Message)); }
        }
    }
}
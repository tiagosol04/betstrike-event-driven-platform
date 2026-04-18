using GestorApostas.Domain.Exceptions;
using gestor_apostas.Dtos.Common;
using gestor_apostas.Dtos.Estatisticas;
using Microsoft.AspNetCore.Mvc;
using GestorApostas.Application.Services.EstatisticaService;

namespace gestor_apostas.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EstatisticasController : ControllerBase
    {
        private readonly IEstatisticaService _estatisticaService;

        public EstatisticasController(IEstatisticaService estatisticaService)
        {
            _estatisticaService = estatisticaService;
        }

        /// <summary>
        /// GET /api/estatisticas/jogo/{codigoJogo}
        /// Estatísticas de um jogo: total apostado, apostas por tipo/estado, margem.
        /// </summary>
        [HttpGet("jogo/{codigoJogo}")]
        public async Task<IActionResult> ObterPorJogo(string codigoJogo)
        {
            try
            {
                var stats = await _estatisticaService.ObterEstatisticasJogoAsync(codigoJogo);

                var response = new EstatisticasJogoResponse
                {
                    CodigoJogo = stats.CodigoJogo,
                    TotalApostado = stats.TotalApostado,
                    NumeroApostas = stats.NumeroApostas,
                    ApostasTipo1 = stats.ApostasTipo1,
                    ApostasTipoX = stats.ApostasTipoX,
                    ApostasTipo2 = stats.ApostasTipo2,
                    ApostasPendentes = stats.ApostasPendentes,
                    ApostasGanhas = stats.ApostasGanhas,
                    ApostasPerdidas = stats.ApostasPerdidas,
                    ApostasAnuladas = stats.ApostasAnuladas,
                    MargemPlataforma = stats.MargemPlataforma
                };

                return Ok(response);
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
        }

        /// <summary>
        /// GET /api/estatisticas/competicao/{competicao}
        /// Estatísticas agregadas: média golos, volume, taxa vitória por resultado.
        /// </summary>
        [HttpGet("competicao/{competicao}")]
        public async Task<IActionResult> ObterPorCompeticao(string competicao)
        {
            try
            {
                var stats = await _estatisticaService.ObterEstatisticasCompeticaoAsync(competicao);

                var response = new EstatisticasCompeticaoResponse
                {
                    Competicao = stats.Competicao,
                    TotalJogos = stats.TotalJogos,
                    MediaGolosPorJogo = stats.MediaGolosPorJogo,
                    VolumeTotalApostado = stats.VolumeTotalApostado,
                    TaxaVitoriaCasa = stats.TaxaVitoriaCasa,
                    TaxaEmpate = stats.TaxaEmpate,
                    TaxaVitoriaFora = stats.TaxaVitoriaFora
                };

                return Ok(response);
            }
            catch (NotFoundException ex) { return NotFound(new ErrorResponse(404, ex.Message)); }
        }
    }
}

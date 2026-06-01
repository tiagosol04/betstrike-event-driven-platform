using GestorApostas.Application.Services.OddsService;
using gestor_apostas.Dtos.Common;
using gestor_apostas.Dtos.Odds;
using Microsoft.AspNetCore.Mvc;

namespace gestor_apostas.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OddsController : ControllerBase
    {
        private readonly IOddsService _oddsService;

        public OddsController(IOddsService oddsService)
        {
            _oddsService = oddsService;
        }

        /// <summary>
        /// GET /api/odds?codigoJogo=FUT-2026-1301
        /// Alias de conveniência para scripts externos.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ObterPorQueryString([FromQuery] string codigoJogo)
        {
            if (string.IsNullOrWhiteSpace(codigoJogo))
                return BadRequest(new ErrorResponse(400, "O parâmetro 'codigoJogo' é obrigatório."));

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
        /// POST /api/odds/lote
        /// Devolve odds para uma lista de jogos numa só chamada (utilizado pela UI e simulador).
        /// Jogos não encontrados são simplesmente omitidos da resposta.
        /// </summary>
        [HttpPost("lote")]
        public async Task<IActionResult> ObterLote([FromBody] OddsLoteRequest request)
        {
            if (request.CodigosJogo is null || request.CodigosJogo.Count == 0)
                return BadRequest(new ErrorResponse(400, "A lista de códigos de jogo não pode estar vazia."));

            var lista = await _oddsService.ObterOddsLoteAsync(request.CodigosJogo);

            var response = lista.Select(o => new OddsResponse
            {
                CodigoJogo = o.CodigoJogo,
                OddCasa    = o.OddCasa,
                OddEmpate  = o.OddEmpate,
                OddFora    = o.OddFora
            });

            return Ok(response);
        }
    }
}

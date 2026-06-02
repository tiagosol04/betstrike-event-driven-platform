using GestorApostas.Application.Services.MultiplaService;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Exceptions;
using gestor_apostas.Dtos.Common;
using gestor_apostas.Dtos.Multiplas;
using Microsoft.AspNetCore.Mvc;

namespace gestor_apostas.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MultiplasController : ControllerBase
    {
        private readonly IMultiplaService _service;

        public MultiplasController(IMultiplaService service)
        {
            _service = service;
        }

        /// <summary>
        /// POST /api/multiplas
        /// Regista uma aposta múltipla. Valida jogos, débita saldo, calcula odd combinada.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Criar([FromBody] CriarMultiplaRequest req)
        {
            try
            {
                var multipla = new MultiplaAposta
                {
                    UtilizadorId  = req.UtilizadorId,
                    ValorApostado = req.ValorApostado,
                    Selecoes      = req.Selecoes.Select(s => new MultiplaSelecao
                    {
                        CodigoJogo = s.CodigoJogo,
                        TipoAposta = s.TipoAposta.ToUpper(),
                        OddMomento = s.OddMomento
                    }).ToList()
                };

                var id = await _service.RegistarMultiplaAsync(multipla);

                return CreatedAtAction(nameof(Listar), null,
                    new CriadoResponse(id, $"Múltipla registada com sucesso. Odd combinada: {multipla.OddCombinada:F4}."));
            }
            catch (NotFoundException ex)      { return NotFound(new ErrorResponse(404, ex.Message)); }
            catch (BusinessRuleException ex)   { return UnprocessableEntity(new ErrorResponse(422, ex.Message)); }
        }

        /// <summary>
        /// GET /api/multiplas?utilizadorId=1
        /// Lista múltiplas de um utilizador com todas as selecções.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] int? utilizadorId)
        {
            if (!utilizadorId.HasValue)
                return BadRequest(new ErrorResponse(400, "O parâmetro utilizadorId é obrigatório."));

            var multiplas = await _service.ListarPorUtilizadorAsync(utilizadorId.Value);

            var response = multiplas.Select(m => new MultiplaResponse
            {
                Id              = m.Id,
                UtilizadorId    = m.UtilizadorId,
                ValorApostado   = m.ValorApostado,
                OddCombinada    = m.OddCombinada,
                PremioPotencial = m.PremioPotencial,
                Estado          = (int)m.Estado,
                EstadoDescricao = m.Estado.ToString(),
                DataHora        = m.DataHora,
                Selecoes        = m.Selecoes.Select(s => new SelecaoResponse
                {
                    Id          = s.Id,
                    CodigoJogo  = s.CodigoJogo,
                    TipoAposta  = s.TipoAposta,
                    OddMomento  = s.OddMomento,
                    Resultado   = s.Resultado,
                    ResultadoDescricao = s.Resultado switch
                    {
                        1    => "Ganha",
                        0    => "Perdida",
                        2    => "Anulada",
                        null => "Pendente",
                        _    => "Desconhecido"
                    }
                }).ToList()
            });

            return Ok(response);
        }
    }
}

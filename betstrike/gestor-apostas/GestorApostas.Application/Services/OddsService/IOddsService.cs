using System.Collections.Generic;
using System.Threading.Tasks;

namespace GestorApostas.Application.Services.OddsService
{
    public record OddsCalculada(string CodigoJogo, decimal OddCasa, decimal OddEmpate, decimal OddFora);

    public interface IOddsService
    {
        Task<OddsCalculada?> ObterOddsAsync(string codigoJogo);
        Task<List<OddsCalculada>> ObterOddsLoteAsync(List<string> codigosJogo);
    }
}

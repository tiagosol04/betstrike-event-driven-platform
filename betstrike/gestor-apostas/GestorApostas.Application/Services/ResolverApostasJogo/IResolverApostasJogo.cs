using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GestorApostas.Application.Services.ResolverApostasJogo
{
    public interface IResolverApostasJogo
    {
        Task ExecuteAsync(
        string codigoJogo,
        CancellationToken cancellationToken = default);
    }
}

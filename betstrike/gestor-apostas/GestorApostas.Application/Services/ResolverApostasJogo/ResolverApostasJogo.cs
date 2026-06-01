using GestorApostas.Application.IRepository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GestorApostas.Application.Services.ResolverApostasJogo
{
    public class ResolverApostasJogo : IResolverApostasJogo
    {
        private readonly IApostaRepository _apostaRepository;

        public ResolverApostasJogo(IApostaRepository apostaRepository)
        {
            _apostaRepository = apostaRepository;
        }

        public async Task ExecuteAsync(
            string codigoJogo,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(codigoJogo))
            {
                throw new ArgumentException(
                    "O código do jogo é obrigatório.",
                    nameof(codigoJogo));
            }

            await _apostaRepository.ResolverApostasJogoAsync(codigoJogo);
        }
    }
}

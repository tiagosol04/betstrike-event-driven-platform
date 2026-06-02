using GestorApostas.Application.IRepository;
using GestorApostas.Application.Services.MultiplaService;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GestorApostas.Application.Services.ResolverApostasJogo
{
    public class ResolverApostasJogo : IResolverApostasJogo
    {
        private readonly IJogoRepository _jogoRepo;
        private readonly IApostaRepository _apostaRepo;
        private readonly IMultiplaService _multiplaService;

        public ResolverApostasJogo(
            IJogoRepository jogoRepo,
            IApostaRepository apostaRepo,
            IMultiplaService multiplaService)
        {
            _jogoRepo = jogoRepo;
            _apostaRepo = apostaRepo;
            _multiplaService = multiplaService;
        }

        public async Task ExecuteAsync(string codigoJogo, CancellationToken cancellationToken = default)
        {
            var jogo = await _jogoRepo.ObterPorCodigoAsync(codigoJogo)
                ?? throw new InvalidOperationException($"Jogo '{codigoJogo}' não encontrado.");

            await _apostaRepo.ResolverApostasJogoAsync(codigoJogo);
        }
    }
}

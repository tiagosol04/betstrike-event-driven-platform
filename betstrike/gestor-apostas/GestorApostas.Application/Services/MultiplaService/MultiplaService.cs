using GestorApostas.Application.IRepository;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Exceptions;

namespace GestorApostas.Application.Services.MultiplaService
{
    public class MultiplaService : IMultiplaService
    {
        private readonly IMultiplaRepository _multiplaRepo;
        private readonly IJogoRepository     _jogoRepo;

        public MultiplaService(IMultiplaRepository multiplaRepo, IJogoRepository jogoRepo)
        {
            _multiplaRepo = multiplaRepo;
            _jogoRepo     = jogoRepo;
        }

        public async Task<int> RegistarMultiplaAsync(MultiplaAposta multipla)
        {
            if (multipla.Selecoes.Count < 2)
                throw new BusinessRuleException("Uma múltipla requer no mínimo 2 selecções.");

            if (multipla.Selecoes.Count > 10)
                throw new BusinessRuleException("Máximo de 10 selecções por múltipla.");

            decimal oddCombinada = 1m;
            var codigosVistos    = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var sel in multipla.Selecoes)
            {
                if (!codigosVistos.Add(sel.CodigoJogo))
                    throw new BusinessRuleException(
                        $"O jogo '{sel.CodigoJogo}' aparece mais de uma vez na múltipla.");

                var jogo = await _jogoRepo.ObterPorCodigoAsync(sel.CodigoJogo)
                    ?? throw new NotFoundException($"Jogo '{sel.CodigoJogo}' não encontrado.");

                if (jogo.Estado is EstadoJogo.Finalizado or EstadoJogo.Cancelado or EstadoJogo.Adiado)
                    throw new BusinessRuleException(
                        $"O jogo '{sel.CodigoJogo}' não está disponível para apostar (estado: {jogo.Estado}).");

                sel.JogoId = jogo.Id;
                oddCombinada *= sel.OddMomento;
            }

            multipla.OddCombinada    = Math.Round(oddCombinada, 4);
            multipla.PremioPotencial = Math.Round(multipla.ValorApostado * multipla.OddCombinada, 2);
            multipla.DataHora        = DateTime.Now;

            // InserirMultiplaAsync é atómico: cria cabeça + selecções + debita saldo numa transação.
            return await _multiplaRepo.InserirMultiplaAsync(multipla);
        }

        public Task<IEnumerable<MultiplaAposta>> ListarPorUtilizadorAsync(int utilizadorId)
            => _multiplaRepo.ListarPorUtilizadorAsync(utilizadorId);

        public async Task ResolverMultiplasParaJogoAsync(
            string codigoJogo, EstadoJogo novoEstado, int? golosCasa, int? golosFora)
        {
            if (novoEstado is not (EstadoJogo.Finalizado or EstadoJogo.Cancelado or EstadoJogo.Adiado))
                return;

            var multiplaIds = (await _multiplaRepo.ObterMultiplaIdsPorCodigoJogoAsync(codigoJogo)).ToList();
            if (!multiplaIds.Any()) return;

            if (novoEstado == EstadoJogo.Finalizado)
                await _multiplaRepo.ResolverSelecoesPorResultadoAsync(codigoJogo, golosCasa ?? 0, golosFora ?? 0);
            else
                await _multiplaRepo.AnularSelecoesPorJogoAsync(codigoJogo);

            foreach (var mid in multiplaIds)
                await _multiplaRepo.ResolverMultiplaAsync(mid);
        }
    }
}

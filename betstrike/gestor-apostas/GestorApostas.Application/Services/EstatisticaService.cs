using GestorApostas.Application.Interfaces;
using GestorApostas.Domain.Exceptions;

namespace GestorApostas.Application.Services
{
    public interface IEstatisticaService
    {
        Task<EstatisticasJogo> ObterEstatisticasJogoAsync(string codigoJogo);
        Task<EstatisticasCompeticao> ObterEstatisticasCompeticaoAsync(string competicao);
    }

    public class EstatisticaService : IEstatisticaService
    {
        private readonly IEstatisticaRepository _estatisticaRepo;

        public EstatisticaService(IEstatisticaRepository estatisticaRepo)
        {
            _estatisticaRepo = estatisticaRepo;
        }

        public async Task<EstatisticasJogo> ObterEstatisticasJogoAsync(string codigoJogo)
        {
            return await _estatisticaRepo.ObterPorJogoAsync(codigoJogo)
                ?? throw new NotFoundException($"Estatísticas do jogo '{codigoJogo}' não encontradas.");
        }

        public async Task<EstatisticasCompeticao> ObterEstatisticasCompeticaoAsync(string competicao)
        {
            return await _estatisticaRepo.ObterPorCompeticaoAsync(competicao)
                ?? throw new NotFoundException($"Estatísticas da competição '{competicao}' não encontradas.");
        }
    }
}

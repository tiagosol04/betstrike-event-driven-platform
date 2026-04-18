using GestorApostas.Application.Interfaces;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Exceptions;

namespace GestorApostas.Application.Services.ResultadoService
{
    public interface IResultadoService
    {
        Task<int> InserirResultadoAsync(string codigoJogo, int golosCasa, int golosFora);
        Task<Resultado> ObterPorCodigoJogoAsync(string codigoJogo);
    }

    public class ResultadoService : IResultadoService
    {
        private readonly IResultadoRepository _resultadoRepo;
        private readonly IJogoRepository _jogoRepo;

        public ResultadoService(IResultadoRepository resultadoRepo, IJogoRepository jogoRepo)
        {
            _resultadoRepo = resultadoRepo;
            _jogoRepo = jogoRepo;
        }

        /// <summary>
        /// Insere resultado final. Só permitido uma vez, só quando jogo está Finalizado.
        /// </summary>
        public async Task<int> InserirResultadoAsync(string codigoJogo, int golosCasa, int golosFora)
        {
            // Verificar se o jogo existe
            var jogo = await _jogoRepo.ObterPorCodigoAsync(codigoJogo)
                ?? throw new NotFoundException($"Jogo '{codigoJogo}' não encontrado.");

            // Só permitir inserir resultado para jogos Finalizados
            if (jogo.Estado != EstadoJogo.Finalizado)
                throw new BusinessRuleException(
                    $"Só é possível inserir resultado para jogos Finalizados. Estado atual: {jogo.Estado}");

            // Verificar se já existe resultado
            var resultadoExistente = await _resultadoRepo.ObterPorCodigoJogoAsync(codigoJogo);
            if (resultadoExistente != null)
                throw new ConflictException($"O jogo '{codigoJogo}' já tem um resultado registado.");

            // Validar golos
            if (golosCasa < 0 || golosFora < 0)
                throw new BusinessRuleException("O número de golos não pode ser negativo.");

            var resultado = new Resultado
            {
                JogoId = jogo.Id,
                GolosCasa = golosCasa,
                GolosFora = golosFora,
                UltimaAtualizacao = DateTime.Now
            };

            return await _resultadoRepo.InserirAsync(resultado);
        }

        public async Task<Resultado> ObterPorCodigoJogoAsync(string codigoJogo)
        {
            return await _resultadoRepo.ObterPorCodigoJogoAsync(codigoJogo)
                ?? throw new NotFoundException($"Resultado do jogo '{codigoJogo}' não encontrado.");
        }
    }
}

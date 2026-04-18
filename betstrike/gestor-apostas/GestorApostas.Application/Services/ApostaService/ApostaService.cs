using GestorApostas.Application.Interfaces;
using GestorApostas.Application.Services.UtilizadorService;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Exceptions;

namespace GestorApostas.Application.Services.ApostaService
{
    public interface IApostaService
    {
        Task<int> RegistarApostaAsync(Aposta aposta);
        Task CancelarApostaAsync(int apostaId);
        Task<Aposta> ObterPorIdAsync(int id);
        Task<IEnumerable<Aposta>> ListarAsync(int? utilizadorId, string? codigoJogo, EstadoAposta? estado, DateTime? dataInicio, DateTime? dataFim);
    }

    public class ApostaService : IApostaService
    {
        private readonly IApostaRepository _apostaRepo;
        private readonly IJogoRepository _jogoRepo;
        private readonly IUtilizadorRepository _utilizadorRepo;

        // Tipos de aposta válidos
        private static readonly HashSet<string> TiposValidos = new() { "1", "X", "2" };

        public ApostaService(
            IApostaRepository apostaRepo,
            IJogoRepository jogoRepo,
            IUtilizadorRepository utilizadorRepo)
        {
            _apostaRepo = apostaRepo;
            _jogoRepo = jogoRepo;
            _utilizadorRepo = utilizadorRepo;
        }

        /// <summary>
        /// Regista uma nova aposta com todas as validações do protocolo.
        /// Fluxo: validar jogo → validar tipo → validar valores → validar saldo → persistir + debitar.
        /// NOTA: O controller já resolve o JogoId a partir do CodigoJogo antes de chamar este método.
        /// </summary>
        public async Task<int> RegistarApostaAsync(Aposta aposta)
        {
            // 1. Validar se o jogo existe (buscar por ID interno)
            var jogo = await _jogoRepo.ObterPorIdAsync(aposta.JogoId)
                ?? throw new NotFoundException("Jogo não encontrado.");

            // 2. Validar se o jogo aceita apostas (só Agendado ou EmCurso para live betting)
            // Protocolo diz: não permitido para Finalizado(3), Cancelado(4), Adiado(5)
            if (jogo.Estado == EstadoJogo.Finalizado ||
                jogo.Estado == EstadoJogo.Cancelado ||
                jogo.Estado == EstadoJogo.Adiado)
            {
                throw new BusinessRuleException(
                    $"Não é permitido apostar em jogos com estado '{jogo.Estado}'. " +
                    $"O jogo deve estar Agendado ou Em Curso.");
            }

            // 3. Validar tipo de aposta
            if (!TiposValidos.Contains(aposta.TipoAposta.ToUpper()))
                throw new BusinessRuleException(
                    $"Tipo de aposta inválido: '{aposta.TipoAposta}'. Valores aceites: 1, X, 2");

            // 4. Validar valor apostado
            if (aposta.ValorApostado <= 0)
                throw new BusinessRuleException("O valor apostado deve ser maior que zero.");

            // 5. Validar odd
            if (aposta.OddMomento <= 1.0m)
                throw new BusinessRuleException("A odd deve ser maior que 1.0.");

            // 6. Validar saldo do utilizador
            var saldo = await _utilizadorRepo.ObterSaldoAsync(aposta.UtilizadorId);
            if (saldo < aposta.ValorApostado)
                throw new BusinessRuleException(
                    $"Saldo insuficiente. Saldo atual: {saldo:F2}€, Valor apostado: {aposta.ValorApostado:F2}€");

            // 7. Registar data/hora
            aposta.DataHora = DateTime.Now;
            aposta.EstadoAposta = EstadoAposta.Pendente;

            // 8. Persistir a aposta + débito do saldo (a SP faz INSERT + cria transação AP)
            return await _apostaRepo.InserirAsync(aposta);
        }

        /// <summary>
        /// Cancela uma aposta pendente. Só permitido se jogo ainda estiver Agendado.
        /// O reembolso é feito pelo Trigger na BD quando o estado muda para Anulada.
        /// </summary>
        public async Task CancelarApostaAsync(int apostaId)
        {
            // Buscar a aposta
            var aposta = await _apostaRepo.ObterPorIdAsync(apostaId)
                ?? throw new NotFoundException($"Aposta #{apostaId} não encontrada.");

            // Só pode cancelar apostas pendentes
            if (aposta.EstadoAposta != EstadoAposta.Pendente)
                throw new BusinessRuleException(
                    $"Só é possível cancelar apostas pendentes. Estado atual: {aposta.EstadoAposta}");

            // Cancelar via SP (a SP valida se o jogo está Agendado e faz o reembolso)
            await _apostaRepo.CancelarAsync(apostaId);
        }

        public async Task<Aposta> ObterPorIdAsync(int id)
        {
            return await _apostaRepo.ObterPorIdAsync(id)
                ?? throw new NotFoundException($"Aposta #{id} não encontrada.");
        }

        public async Task<IEnumerable<Aposta>> ListarAsync(
            int? utilizadorId, string? codigoJogo, EstadoAposta? estado,
            DateTime? dataInicio, DateTime? dataFim)
        {
            return await _apostaRepo.ListarAsync(utilizadorId, codigoJogo, estado, dataInicio, dataFim);
        }
    }
}

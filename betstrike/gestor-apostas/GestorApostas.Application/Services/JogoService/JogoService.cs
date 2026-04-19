using GestorApostas.Application.IRepository;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Exceptions;
using System.Text.RegularExpressions;

namespace GestorApostas.Application.Services.JogoService
{
    public class JogoService : IJogoService
    {
        private readonly IJogoRepository _jogoRepo;

        // Regex para validar formato FUT-AAAA-JJNN
        private static readonly Regex CodigoJogoRegex = new(@"^FUT-\d{4}-\d{4}$", RegexOptions.Compiled);

        public JogoService(IJogoRepository jogoRepo)
        {
            _jogoRepo = jogoRepo;
        }

        public async Task<int> InserirJogoAsync(Jogo jogo)
        {
            // Validar formato do código do jogo
            if (!CodigoJogoRegex.IsMatch(jogo.CodigoJogo))
                throw new BusinessRuleException(
                    $"Formato de código inválido: '{jogo.CodigoJogo}'. Formato esperado: FUT-AAAA-JJNN (ex: FUT-2025-0103)");

            // A unicidade é validada pela SP (UNIQUE constraint), mas podemos verificar antes
            var existente = await _jogoRepo.ObterPorCodigoAsync(jogo.CodigoJogo);
            if (existente != null)
                throw new ConflictException($"Já existe um jogo com o código '{jogo.CodigoJogo}'.");

            // Inserir via SP
            return await _jogoRepo.InserirAsync(jogo);
        }

        //public async Task AtualizarEstadoResultadoAsync(string codigoJogo, EstadoJogo novoEstado, int? golosCasa, int? golosFora)
        //{
        //    // Verificar se o jogo existe
        //    var jogo = await _jogoRepo.ObterPorCodigoAsync(codigoJogo)
        //        ?? throw new NotFoundException($"Jogo '{codigoJogo}' não encontrado.");

        //    // Validar transição de estado
        //    ValidarTransicaoEstado(jogo.Estado, novoEstado);

        //    // Atualizar na BD — a SP trata de tudo internamente:
        //    // 1. Atualiza o estado do jogo
        //    // 2. Insere/atualiza o resultado (golos) se aplicável
        //    // 3. Resolve apostas automaticamente se estado terminal (Finalizado/Cancelado/Adiado)
        //    await _jogoRepo.AtualizarEstadoResultadoAsync(codigoJogo, novoEstado, golosCasa, golosFora);
        //}

        public async Task AtualizarEstadoResultadoAsync(string codigoJogo, EstadoJogo novoEstado, int? golosCasa, int? golosFora)
        {
            var jogo = await _jogoRepo.ObterPorCodigoAsync(codigoJogo)
                ?? throw new NotFoundException($"Jogo '{codigoJogo}' não encontrado.");

            var estadoMudou = jogo.Estado != novoEstado;

            if (estadoMudou)
            {
                ValidarTransicaoEstado(jogo.Estado, novoEstado);
            }

            await _jogoRepo.AtualizarEstadoResultadoAsync(codigoJogo, novoEstado, golosCasa, golosFora);

            // Não resolver apostas aqui se a SP já o faz
        }

        public async Task<Jogo> ObterPorCodigoAsync(string codigoJogo)
        {
            return await _jogoRepo.ObterPorCodigoAsync(codigoJogo)
                ?? throw new NotFoundException($"Jogo '{codigoJogo}' não encontrado.");
        }

        public async Task<IEnumerable<Jogo>> ListarAsync(DateTime? data, EstadoJogo? estado, string? competicao)
        {
            return await _jogoRepo.ListarAsync(data, estado, competicao);
        }

        public async Task RemoverAsync(string codigoJogo)
        {
            var jogo = await _jogoRepo.ObterPorCodigoAsync(codigoJogo)
                ?? throw new NotFoundException($"Jogo '{codigoJogo}' não encontrado.");

            // Só é permitido remover jogos no estado Agendado
            if (jogo.Estado != EstadoJogo.Agendado)
                throw new BusinessRuleException(
                    $"Só é possível remover jogos no estado Agendado. Estado atual: {jogo.Estado}");

            await _jogoRepo.RemoverAsync(codigoJogo);
        }

        // ========== Regras de Transição de Estado ==========

        /// <summary>
        /// Valida se a transição de estado é permitida.
        /// Agendado → EmCurso, Cancelado, Adiado
        /// EmCurso → Finalizado
        /// Finalizado, Cancelado, Adiado → NENHUM (estados terminais)
        /// </summary>
        private static void ValidarTransicaoEstado(EstadoJogo estadoAtual, EstadoJogo novoEstado)
        {
            var transicaoValida = (estadoAtual, novoEstado) switch
            {
                (EstadoJogo.Agendado, EstadoJogo.EmCurso) => true,
                (EstadoJogo.Agendado, EstadoJogo.Cancelado) => true,
                (EstadoJogo.Agendado, EstadoJogo.Adiado) => true,
                (EstadoJogo.EmCurso, EstadoJogo.Finalizado) => true,
                _ => false
            };

            if (!transicaoValida)
                throw new BusinessRuleException(
                    $"Transição de estado inválida: {estadoAtual} → {novoEstado}. " +
                    $"Um jogo {estadoAtual} não pode transitar para {novoEstado}.");
        }
    }
}
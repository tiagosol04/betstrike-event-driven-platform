using System.Collections.Concurrent;
using GestorApostas.Application.IRepository;
using GestorApostas.Application.Services.ResultadoService;
using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using GestorApostas.Domain.Exceptions;

namespace GestorApostas.Infrastructure.Repositories.InMemory
{
    // ================================================================
    // REPOSITÓRIOS IN-MEMORY
    // Permitem correr a API e o consumer RabbitMQ sem base de dados.
    // Quando o colega montar o SQL Server, basta trocar o registo no DI
    // para usar os repositórios Dapper (já existem na pasta Repositories/).
    // ================================================================

    public class InMemoryJogoRepository : IJogoRepository
    {
        // ConcurrentDictionary para thread-safety (RabbitMQ consumer corre em paralelo)
        private readonly ConcurrentDictionary<string, Jogo> _jogos = new();
        private int _nextId = 1;

        public Task<int> InserirAsync(Jogo jogo)
        {
            if (_jogos.ContainsKey(jogo.CodigoJogo))
                throw new ConflictException($"Já existe jogo com código '{jogo.CodigoJogo}'.");

            jogo.Id = Interlocked.Increment(ref _nextId);
            _jogos[jogo.CodigoJogo] = jogo;
            return Task.FromResult(jogo.Id);
        }

        public Task AtualizarEstadoResultadoAsync(string codigoJogo, EstadoJogo novoEstado, int? golosCasa, int? golosFora)
        {
            if (!_jogos.TryGetValue(codigoJogo, out var jogo))
                throw new NotFoundException($"Jogo '{codigoJogo}' não encontrado.");

            jogo.Estado = novoEstado;
            return Task.CompletedTask;
        }

        public Task<Jogo?> ObterPorIdAsync(int id)
        {
            var jogo = _jogos.Values.FirstOrDefault(j => j.Id == id);
            return Task.FromResult(jogo);
        }

        public Task<Jogo?> ObterPorCodigoAsync(string codigoJogo)
        {
            _jogos.TryGetValue(codigoJogo, out var jogo);
            return Task.FromResult(jogo);
        }

        public Task<IEnumerable<Jogo>> ListarAsync(DateTime? data, EstadoJogo? estado, string? competicao)
        {
            var query = _jogos.Values.AsEnumerable();
            if (data.HasValue) query = query.Where(j => j.DataHora.Date == data.Value.Date);
            if (estado.HasValue) query = query.Where(j => j.Estado == estado.Value);
            if (!string.IsNullOrEmpty(competicao)) query = query.Where(j => j.Competicao == competicao);
            return Task.FromResult(query.OrderByDescending(j => j.DataHora).AsEnumerable());
        }

        public Task RemoverAsync(string codigoJogo)
        {
            if (!_jogos.TryRemove(codigoJogo, out _))
                throw new NotFoundException($"Jogo '{codigoJogo}' não encontrado.");
            return Task.CompletedTask;
        }
    }

    // ================================================================

    public class InMemoryApostaRepository : IApostaRepository
    {
        private readonly ConcurrentDictionary<int, Aposta> _apostas = new();
        private int _nextId = 1;

        public Task<int> InserirAsync(Aposta aposta)
        {
            aposta.Id = Interlocked.Increment(ref _nextId);
            _apostas[aposta.Id] = aposta;
            return Task.FromResult(aposta.Id);
        }

        public Task CancelarAsync(int apostaId)
        {
            if (_apostas.TryGetValue(apostaId, out var aposta))
                aposta.EstadoAposta = EstadoAposta.Anulada;
            return Task.CompletedTask;
        }

        public Task ResolverApostasJogoAsync(string codigoJogo)
        {
            // Simplificado: marca pendentes como ganhas (a lógica real está na SP)
            // Este in-memory é só para testar o fluxo, não replica a lógica de resolução
            return Task.CompletedTask;
        }

        public Task<Aposta?> ObterPorIdAsync(int id)
        {
            _apostas.TryGetValue(id, out var aposta);
            return Task.FromResult(aposta);
        }

        public Task<IEnumerable<Aposta>> ListarAsync(int? utilizadorId, string? codigoJogo, EstadoAposta? estado, DateTime? dataInicio, DateTime? dataFim)
        {
            var query = _apostas.Values.AsEnumerable();
            if (utilizadorId.HasValue) query = query.Where(a => a.UtilizadorId == utilizadorId);
            if (estado.HasValue) query = query.Where(a => a.EstadoAposta == estado);
            if (dataInicio.HasValue) query = query.Where(a => a.DataHora >= dataInicio);
            if (dataFim.HasValue) query = query.Where(a => a.DataHora <= dataFim);
            return Task.FromResult(query.OrderByDescending(a => a.DataHora).AsEnumerable());
        }
    }

    // ================================================================

    public class InMemoryResultadoRepository : IResultadoRepository
    {
        private readonly ConcurrentDictionary<int, Resultado> _resultados = new(); // Key = JogoId
        private int _nextId = 1;

        public Task<int> InserirAsync(Resultado resultado)
        {
            resultado.Id = Interlocked.Increment(ref _nextId);
            _resultados[resultado.JogoId] = resultado;
            return Task.FromResult(resultado.Id);
        }

        public Task<Resultado?> ObterPorCodigoJogoAsync(string codigoJogo)
        {
            // Simplificado — precisaria de resolver código → ID
            // Por agora devolve null (a lógica real está na SP)
            return Task.FromResult<Resultado?>(null);
        }
    }

    // ================================================================

    public class InMemoryUtilizadorRepository : IUtilizadorRepository
    {
        private readonly ConcurrentDictionary<int, Utilizador> _utilizadores = new();
        private readonly ConcurrentDictionary<int, decimal> _saldos = new();
        private int _nextId = 1;

        public Task<int> CriarAsync(Utilizador utilizador)
        {
            utilizador.Id = Interlocked.Increment(ref _nextId);
            _utilizadores[utilizador.Id] = utilizador;
            _saldos[utilizador.Id] = 50.00m;
            return Task.FromResult(utilizador.Id);
        }

        public Task<Utilizador?> ObterPorIdAsync(int id)
        {
            _utilizadores.TryGetValue(id, out var u);
            return Task.FromResult(u);
        }

        public Task<decimal> ObterSaldoAsync(int utilizadorId)
        {
            if (!_saldos.TryGetValue(utilizadorId, out var saldo))
                throw new NotFoundException($"Saldo do utilizador #{utilizadorId} não encontrado.");
            return Task.FromResult(saldo);
        }

        public Task DepositarAsync(int utilizadorId, decimal valor)
        {
            if (!_saldos.ContainsKey(utilizadorId))
                throw new NotFoundException($"Utilizador #{utilizadorId} não encontrado.");
            _saldos[utilizadorId] += valor;
            return Task.CompletedTask;
        }
    }

    // ================================================================

    public class InMemoryEstatisticaRepository : IEstatisticaRepository
    {
        public Task<EstatisticasJogo?> ObterPorJogoAsync(string codigoJogo)
        {
            // Stub — retorna dados dummy para testar endpoint
            return Task.FromResult<EstatisticasJogo?>(new EstatisticasJogo
            {
                CodigoJogo = codigoJogo,
                TotalApostado = 0, NumeroApostas = 0
            });
        }

        public Task<EstatisticasCompeticao?> ObterPorCompeticaoAsync(string competicao)
        {
            return Task.FromResult<EstatisticasCompeticao?>(new EstatisticasCompeticao
            {
                Competicao = competicao,
                TotalJogos = 0
            });
        }
    }
}

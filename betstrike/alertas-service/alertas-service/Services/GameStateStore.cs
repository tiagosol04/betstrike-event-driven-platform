using System.Collections.Concurrent;

namespace alertas_service.Services
{
    public sealed class GameStateStore
    {
        private readonly ConcurrentDictionary<string, GameState> _states = new();

        public GameState GetOrCreate(string codigoJogo)
        {
            return _states.GetOrAdd(codigoJogo, _ => new GameState());
        }

        public sealed class GameState
        {
            public int? LastEstado { get; set; }
            public bool Finalizado { get; set; }
            public DateTime? LastEventAtUtc { get; set; }
            public DateTime? LastFinalizadoAtUtc { get; set; }

            public Queue<DateTime> RecentEventsUtc { get; } = new();
        }
    }
}

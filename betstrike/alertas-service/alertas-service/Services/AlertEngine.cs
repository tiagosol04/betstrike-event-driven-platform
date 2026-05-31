using alertas_service.Messages;
using alertas_service.Metrics;
using alertas_service.Models;
using alertas_service.Rules;

namespace alertas_service.Services
{
    public sealed class AlertEngine
    {
        private readonly IEnumerable<IAlertRule> _rules;
        private readonly AlertStore _alertStore;
        private readonly GameStateStore _gameStateStore;
        private readonly ILogger<AlertEngine> _logger;

        public AlertEngine(
            IEnumerable<IAlertRule> rules,
            AlertStore alertStore,
            GameStateStore gameStateStore,
            ILogger<AlertEngine> logger)
        {
            _rules = rules;
            _alertStore = alertStore;
            _gameStateStore = gameStateStore;
            _logger = logger;
        }

        public void Evaluate(JogoEventMessage message)
        {
            var context = new AlertEvaluationContext
            {
                GameStateStore = _gameStateStore,
                NowUtc = DateTime.UtcNow
            };

            foreach (var rule in _rules)
            {
                var results = rule.Evaluate(message, context);

                foreach (var result in results)
                {
                    var alerta = new Alerta
                    {
                        RuleId = result.RuleId,
                        Tipo = result.Tipo,
                        Severidade = result.Severidade,
                        Mensagem = result.Mensagem,
                        CodigoJogo = result.CodigoJogo,
                        Competicao = result.Competicao,
                        Fingerprint = result.Fingerprint,
                        CriadoEmUtc = DateTime.UtcNow
                    };

                    var added = _alertStore.TryAdd(alerta);

                    if (!added)
                    {
                        AlertasMetrics.AlertasSuprimidosTotal
                            .WithLabels(result.RuleId)
                            .Inc();

                        continue;
                    }

                    AlertasMetrics.AlertasGeradosTotal
                        .WithLabels(
                            result.RuleId,
                            result.Tipo,
                            result.Severidade.ToString())
                        .Inc();

                    AlertasMetrics.AlertasAtivos
                        .Set(_alertStore.CountAtivos);

                    _logger.LogWarning(
                        "ALERTA GERADO. RuleId={RuleId}, Tipo={Tipo}, Severidade={Severidade}, CodigoJogo={CodigoJogo}, Mensagem={Mensagem}",
                        alerta.RuleId,
                        alerta.Tipo,
                        alerta.Severidade,
                        alerta.CodigoJogo,
                        alerta.Mensagem);
                }
            }

            AtualizarEstado(message);
        }

        private void AtualizarEstado(JogoEventMessage message)
        {
            if (string.IsNullOrWhiteSpace(message.CodigoJogo))
            {
                return;
            }

            var state = _gameStateStore.GetOrCreate(message.CodigoJogo);

            state.LastEstado = Math.Max(
                state.LastEstado ?? message.Estado,
                message.Estado);

            state.LastEventAtUtc = DateTime.UtcNow;

            var tipoEvento = message.TipoEvento?.Trim().ToLowerInvariant();

            if (tipoEvento == "jogo.finalizado" || message.Estado == 3)
            {
                state.Finalizado = true;
                state.LastFinalizadoAtUtc ??= DateTime.UtcNow;
            }

            AlertasMetrics.AlertasAtivos
                .Set(_alertStore.CountAtivos);
        }
    }
}

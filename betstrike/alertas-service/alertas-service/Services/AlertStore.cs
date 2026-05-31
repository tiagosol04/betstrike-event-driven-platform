using alertas_service.Models;

namespace alertas_service.Services
{
    public class AlertStore
    {
        private readonly object _lock = new();

        private readonly List<Alerta> _alertas = new();
        private readonly Dictionary<string, DateTime> _lastFingerprintSeenUtc = new();

        private static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(5);

        public bool TryAdd(Alerta alerta)
        {
            lock (_lock)
            {
                if (_lastFingerprintSeenUtc.TryGetValue(alerta.Fingerprint, out var lastSeen))
                {
                    if (DateTime.UtcNow - lastSeen < Cooldown)
                    {
                        return false;
                    }
                }

                _lastFingerprintSeenUtc[alerta.Fingerprint] = DateTime.UtcNow;

                _alertas.Insert(0, alerta);

                if (_alertas.Count > 500)
                {
                    _alertas.RemoveRange(500, _alertas.Count - 500);
                }

                return true;
            }
        }

        public IReadOnlyList<Alerta> GetAll()
        {
            lock (_lock)
            {
                return _alertas.ToList();
            }
        }

        public IReadOnlyList<Alerta> GetAtivos()
        {
            lock (_lock)
            {
                return _alertas
                    .Where(a => a.Status == AlertStatus.Ativo)
                    .ToList();
            }
        }

        public bool Acknowledge(Guid id)
        {
            lock (_lock)
            {
                var alerta = _alertas.FirstOrDefault(a => a.Id == id);

                if (alerta is null)
                {
                    return false;
                }

                alerta.Status = AlertStatus.Reconhecido;
                alerta.ReconhecidoEmUtc = DateTime.UtcNow;

                return true;
            }
        }

        public bool Resolve(Guid id)
        {
            lock (_lock)
            {
                var alerta = _alertas.FirstOrDefault(a => a.Id == id);

                if (alerta is null)
                {
                    return false;
                }

                alerta.Status = AlertStatus.Resolvido;
                alerta.ResolvidoEmUtc = DateTime.UtcNow;

                return true;
            }
        }

        public void Clear()
        {
            lock (_lock)
            {
                _alertas.Clear();
                _lastFingerprintSeenUtc.Clear();
            }
        }

        public int CountAtivos
        {
            get
            {
                lock (_lock)
                {
                    return _alertas.Count(a => a.Status == AlertStatus.Ativo);
                }
            }
        }
    }
}

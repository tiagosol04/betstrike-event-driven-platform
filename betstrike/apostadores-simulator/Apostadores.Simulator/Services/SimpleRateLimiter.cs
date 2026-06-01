namespace Apostadores.Simulator.Services;

public sealed class SimpleRateLimiter
{
    private readonly Queue<DateTime> _timestamps = new();
    private readonly object _lock = new();

    public bool CanExecute(int maxPerMinute)
    {
        lock (_lock)
        {
            var now = DateTime.UtcNow;

            while (_timestamps.Count > 0 &&
                   now - _timestamps.Peek() > TimeSpan.FromMinutes(1))
            {
                _timestamps.Dequeue();
            }

            if (_timestamps.Count >= maxPerMinute)
            {
                return false;
            }

            _timestamps.Enqueue(now);
            return true;
        }
    }
}
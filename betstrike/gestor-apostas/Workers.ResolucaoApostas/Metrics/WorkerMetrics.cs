using Prometheus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Workers.ResolucaoApostas.Metrics
{
    public static class WorkerMetrics
    {
        public static readonly Counter JobsRecebidosTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_worker_resolucao_jobs_recebidos_total",
                "Total de jobs de resolução de apostas recebidos pelo worker.");

        public static readonly Counter JobsProcessadosTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_worker_resolucao_jobs_processados_total",
                "Total de jobs de resolução de apostas processados com sucesso.");

        public static readonly Counter JobsFalhadosTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_worker_resolucao_jobs_falhados_total",
                "Total de jobs de resolução de apostas que falharam.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "motivo" }
                });

        public static readonly Counter JobsRetryTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_worker_resolucao_jobs_retry_total",
                "Total de jobs enviados para retry.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "tentativa" }
                });

        public static readonly Counter JobsDlqTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_worker_resolucao_jobs_dlq_total",
                "Total de jobs enviados para DLQ.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "motivo" }
                });

        public static readonly Histogram JobDurationSeconds = Prometheus.Metrics
            .CreateHistogram(
                "betstrike_worker_resolucao_job_duration_seconds",
                "Tempo de processamento dos jobs de resolução de apostas.",
                new HistogramConfiguration
                {
                    Buckets = Histogram.ExponentialBuckets(
                        start: 0.05,
                        factor: 2,
                        count: 10)
                });

        public static readonly Counter JobsPorPrioridadeTotal = Prometheus.Metrics
            .CreateCounter(
                "betstrike_worker_resolucao_jobs_por_prioridade_total",
                "Total de jobs processados por nível de prioridade.",
                new CounterConfiguration
                {
                    LabelNames = new[] { "nivel" }
                });
    }
}

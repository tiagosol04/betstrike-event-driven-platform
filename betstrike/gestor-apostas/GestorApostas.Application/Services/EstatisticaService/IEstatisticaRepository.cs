namespace GestorApostas.Application.Services.EstatisticaService
{
    /// <summary>
    /// Contrato para consultas de estatísticas via Stored Procedures.
    /// </summary>
    public interface IEstatisticaRepository
    {
        /// <summary>
        /// Estatísticas de um jogo: total apostado, nº apostas por tipo,
        /// nº apostas por estado e margem da plataforma.
        /// </summary>
        Task<EstatisticasJogo?> ObterPorJogoAsync(string codigoJogo);

        /// <summary>
        /// Estatísticas agregadas por competição: média de golos por jogo,
        /// volume total apostado e taxa de vitória por resultado (1, X, 2).
        /// </summary>
        Task<EstatisticasCompeticao?> ObterPorCompeticaoAsync(string competicao);
    }

    // --- Classes de resultado para estatísticas ---
    // Vivem aqui porque são "read models" específicos de consulta, não entidades de domínio.

    public class EstatisticasJogo
    {
        public string CodigoJogo { get; set; } = string.Empty;
        public decimal TotalApostado { get; set; }
        public int NumeroApostas { get; set; }
        public int ApostasTipo1 { get; set; }
        public int ApostasTipoX { get; set; }
        public int ApostasTipo2 { get; set; }
        public int ApostasPendentes { get; set; }
        public int ApostasGanhas { get; set; }
        public int ApostasPerdidas { get; set; }
        public int ApostasAnuladas { get; set; }
        public decimal MargemPlataforma { get; set; }
    }

    public class EstatisticasCompeticao
    {
        public string Competicao { get; set; } = string.Empty;
        public int TotalJogos { get; set; }
        public decimal MediaGolosPorJogo { get; set; }
        public decimal VolumeTotalApostado { get; set; }
        public decimal TaxaVitoriaCasa { get; set; }
        public decimal TaxaEmpate { get; set; }
        public decimal TaxaVitoriaFora { get; set; }
    }
}

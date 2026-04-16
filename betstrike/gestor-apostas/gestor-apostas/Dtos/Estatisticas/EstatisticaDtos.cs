namespace gestor_apostas.Dtos.Estatisticas
{
    public class EstatisticasJogoResponse
    {
        public string CodigoJogo { get; set; } = string.Empty;
        public decimal TotalApostado { get; set; }
        public int NumeroApostas { get; set; }

        // Apostas por tipo
        public int ApostasTipo1 { get; set; }
        public int ApostasTipoX { get; set; }
        public int ApostasTipo2 { get; set; }

        // Apostas por estado
        public int ApostasPendentes { get; set; }
        public int ApostasGanhas { get; set; }
        public int ApostasPerdidas { get; set; }
        public int ApostasAnuladas { get; set; }

        public decimal MargemPlataforma { get; set; }
    }

    public class EstatisticasCompeticaoResponse
    {
        public string Competicao { get; set; } = string.Empty;
        public int TotalJogos { get; set; }
        public decimal MediaGolosPorJogo { get; set; }
        public decimal VolumeTotalApostado { get; set; }

        // Taxa de vitória por resultado
        public decimal TaxaVitoriaCasa { get; set; }
        public decimal TaxaEmpate { get; set; }
        public decimal TaxaVitoriaFora { get; set; }
    }
}

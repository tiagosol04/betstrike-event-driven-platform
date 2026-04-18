using GestorApostas.Domain.Enums;

namespace GestorApostas.Domain.Entities
{
    /// <summary>
    /// Representa um jogo de futebol sincronizado a partir da Plataforma de Resultados.
    /// O código do jogo segue o formato FUT-AAAA-JJNN (ex: FUT-2025-0103).
    /// A chave primária é um Id interno auto-incrementado.
    /// </summary>
    public class Jogo
    {
        public int Id { get; set; }

        /// <summary>Código único no formato FUT-AAAA-JJNN</summary>
        public string CodigoJogo { get; set; } = string.Empty;

        /// <summary>Data e hora de início do jogo</summary>
        public DateTime DataHora { get; set; }

        /// <summary>Nome da equipa anfitriã</summary>
        public string EquipaCasa { get; set; } = string.Empty;

        /// <summary>Nome da equipa visitante</summary>
        public string EquipaFora { get; set; } = string.Empty;

        /// <summary>Tipo de competição (ex: "Primeira Liga", "Liga dos Campeões")</summary>
        public string Competicao { get; set; } = string.Empty;

        /// <summary>Estado atual do jogo (1 a 5)</summary>
        public EstadoJogo Estado { get; set; } = EstadoJogo.Agendado;

        // --- Campos auxiliares que a API pode devolver nos detalhes ---

        /// <summary>Número de apostas pendentes (preenchido em consultas de detalhe)</summary>
        public int? NumeroApostasPendentes { get; set; }

        /// <summary>Volume total apostado (preenchido em consultas de detalhe)</summary>
        public decimal? VolumeTotalApostado { get; set; }
    }
}

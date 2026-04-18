namespace GestorApostas.Domain.Entities
{
    /// <summary>
    /// Resultado final de um jogo de futebol (relação 1:1 com Jogo).
    /// Só pode ser inserido quando o jogo está Finalizado (estado 3).
    /// Cada jogo só pode ter um resultado.
    /// FK para Jogo com DELETE CASCADE.
    /// </summary>
    public class Resultado
    {
        public int Id { get; set; }

        /// <summary>FK para a entidade Jogo</summary>
        public int JogoId { get; set; }

        /// <summary>Total de golos marcados pela equipa da casa (90 min)</summary>
        public int GolosCasa { get; set; }

        /// <summary>Total de golos marcados pela equipa visitante (90 min)</summary>
        public int GolosFora { get; set; }

        /// <summary>Data e hora da última atualização do resultado</summary>
        public DateTime UltimaAtualizacao { get; set; }
    }
}

using GestorApostas.Domain.Enums;

namespace GestorApostas.Domain.Entities
{
    /// <summary>
    /// Aposta individual de um utilizador sobre um jogo específico.
    /// A odd é guardada no momento do registo (imutável) porque determina o prémio final.
    /// O débito do valor é feito imediatamente no registo (transação AP).
    /// </summary>
    public class Aposta
    {
        public int Id { get; set; }

        /// <summary>FK para o jogo apostado</summary>
        public int JogoId { get; set; }

        /// <summary>
        /// Código do jogo (ex: FUT-2025-0102).
        /// Não é persistido diretamente na tabela Aposta; é preenchido quando a aposta
        /// é devolvida em queries que fazem join com a tabela Jogo.
        /// Útil para respostas da API e dashboards.
        /// </summary>
        public string? CodigoJogo { get; set; }

        /// <summary>Id do utilizador que fez a aposta</summary>
        public int UtilizadorId { get; set; }

        /// <summary>Tipo de aposta: "1" (casa), "X" (empate), "2" (fora)</summary>
        public string TipoAposta { get; set; } = string.Empty;

        /// <summary>Montante apostado em euros (> 0)</summary>
        public decimal ValorApostado { get; set; }

        /// <summary>Odd em vigor no momento do registo (> 1.0). Prémio = Valor × Odd</summary>
        public decimal OddMomento { get; set; }

        /// <summary>Estado atual da aposta (Pendente, Ganha, Perdida, Anulada)</summary>
        public EstadoAposta EstadoAposta { get; set; } = EstadoAposta.Pendente;

        /// <summary>Data e hora de realização da aposta</summary>
        public DateTime DataHora { get; set; }

        // --- Campo calculado ---

        /// <summary>Prémio potencial = ValorApostado × OddMomento</summary>
        public decimal PremioPotencial => ValorApostado * OddMomento;
    }
}
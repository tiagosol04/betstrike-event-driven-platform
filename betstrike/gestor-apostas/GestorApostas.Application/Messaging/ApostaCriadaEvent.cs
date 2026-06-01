using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GestorApostas.Application.Messaging
{
    public sealed class ApostaCriadaEvent
    {
        public string TipoEvento { get; set; } = "aposta.criada";

        public int ApostaId { get; set; }
        public int UtilizadorId { get; set; }

        public string CodigoJogo { get; set; } = string.Empty;
        public string? Competicao { get; set; }

        public string TipoAposta { get; set; } = string.Empty;

        public decimal ValorApostado { get; set; }
        public decimal Odd { get; set; }

        public decimal PremioPotencial { get; set; }

        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    }
}

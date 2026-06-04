using GestorApostas.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Workers.ResolucaoApostas.Messages
{
    public sealed class ResolverApostasJogoMessage
    {
        public Guid MessageId { get; set; }
        public string CodigoJogo { get; set; } = string.Empty;

        public EstadoJogo Estado { get; set; }

        public int? GolosCasa { get; set; }
        public int? GolosFora { get; set; }

        public byte Prioridade { get; set; } = 5;

        public DateTime CriadoEm { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Workers.ResolucaoApostas.Messages
{
    public class ResolverApostasJogoMessage
    {
        public Guid MessageId { get; set; }
        public string CodigoJogo { get; set; } = string.Empty;
        public DateTime CriadoEm { get; set; }
    }
}

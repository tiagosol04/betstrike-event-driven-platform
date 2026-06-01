using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GestorApostas.Application.Messaging
{
    public interface IApostaEventPublisher
    {
        Task PublishApostaCriadaAsync(
            ApostaCriadaEvent evento,
            CancellationToken cancellationToken = default);
    }
}

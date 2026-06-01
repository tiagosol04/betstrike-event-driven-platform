using GestorApostas.Application.Messaging;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GestorApostas.Infrastructure.Messaging
{
    public sealed class NullApostaEventPublisher : IApostaEventPublisher
    {
        private readonly ILogger<NullApostaEventPublisher> _logger;

        public NullApostaEventPublisher(
            ILogger<NullApostaEventPublisher> logger)
        {
            _logger = logger;
        }

        public Task PublishApostaCriadaAsync(
            ApostaCriadaEvent evento,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Publisher Kafka de apostas inativo. Evento ignorado. ApostaId={ApostaId}",
                evento.ApostaId);

            return Task.CompletedTask;
        }
    }
}

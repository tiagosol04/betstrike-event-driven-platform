using GeradorDadosFutebol.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services.PublishMatchdayScheduleService
{
    public interface IPublishMatchdayScheduleService
    {
        Task PublicarJornadaAsync(Jornada jornada, CancellationToken cancellationToken);
    }
}

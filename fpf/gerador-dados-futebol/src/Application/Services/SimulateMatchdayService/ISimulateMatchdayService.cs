using GeradorDadosFutebol.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services.SimulateMatchdayService
{
    public interface ISimulateMatchdayService
    {
        Task SimularJornadaAsync(Jornada jornada, CancellationToken cancellationToken);
    }
}

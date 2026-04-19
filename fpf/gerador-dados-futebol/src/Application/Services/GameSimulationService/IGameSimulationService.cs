using GeradorDadosFutebol.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services.GameSimulationService
{
    public interface IGameSimulationService
    {
        Task SimularAsync(Jogo jogo, CancellationToken cancellationToken);
    }
}

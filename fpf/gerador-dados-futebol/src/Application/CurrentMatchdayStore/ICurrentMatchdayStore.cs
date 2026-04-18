using GeradorDadosFutebol.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.CurrentMatchdayStore
{
    public interface ICurrentMatchdayStore
    {
        Jornada? GetJornada();
        void StoreJornada(Jornada jornada);
        void ClearJornada();
    }
}

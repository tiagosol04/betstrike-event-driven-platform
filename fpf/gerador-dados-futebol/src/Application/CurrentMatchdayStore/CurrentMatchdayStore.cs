using GeradorDadosFutebol.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.CurrentMatchdayStore
{
    public class CurrentMatchdayStore : ICurrentMatchdayStore
    {
        private Jornada? jornadaAtual;

        public Jornada? GetJornada()
        {
            return jornadaAtual;
        }

        public void StoreJornada(Jornada jornada)
        {
            jornadaAtual = jornada;
        }

        public void ClearJornada()
        {
            jornadaAtual = null;
        }
    }
}

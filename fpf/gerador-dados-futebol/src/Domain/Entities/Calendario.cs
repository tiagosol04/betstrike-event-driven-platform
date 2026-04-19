using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Domain.Entities;

public class Calendario
{
    public IReadOnlyCollection<Jornada> Jornadas { get; }

    public Calendario(IReadOnlyCollection<Jornada> jornadas)
    {
        if (jornadas is null || jornadas.Count == 0)
            throw new ArgumentException("O calendário tem de conter jornadas.", nameof(jornadas));

        Jornadas = jornadas;
    }
}

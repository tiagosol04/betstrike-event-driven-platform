using GeradorDadosFutebol.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services.GenerateFixtureService
{
    public interface IGenerateFixtureService
    {
        Jornada GerarJornada(int ano, int numeroJornada);
    }
}

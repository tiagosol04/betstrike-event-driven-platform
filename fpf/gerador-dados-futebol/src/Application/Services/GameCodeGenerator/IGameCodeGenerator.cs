using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services.GameCodeGenerator
{
    public interface IGameCodeGenerator
    {
        string Gerar(int ano, int numeroJornada, int numeroJogo);
    }
}

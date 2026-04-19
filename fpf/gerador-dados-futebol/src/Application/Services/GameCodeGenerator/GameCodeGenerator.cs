using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services.GameCodeGenerator
{
    public class GameCodeGenerator : IGameCodeGenerator
    {
        public string Gerar(int ano, int numeroJornada, int numeroJogo)
        {
            return $"FUT-{ano}-{numeroJornada:D2}{numeroJogo:D2}";
        }
    }
}

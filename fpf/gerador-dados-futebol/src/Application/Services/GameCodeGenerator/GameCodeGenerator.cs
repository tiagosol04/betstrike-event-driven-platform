using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services.GameCodeGenerator
{
    public class GameCodeGenerator : IGameCodeGenerator
    {
        public string Gerar(int numeroJornada, int numeroJogo)
        {
            var ano = DateTime.UtcNow.Year;
            return $"FUT-{ano}-{numeroJornada:D2}{numeroJogo:D2}";
        }
    }
}

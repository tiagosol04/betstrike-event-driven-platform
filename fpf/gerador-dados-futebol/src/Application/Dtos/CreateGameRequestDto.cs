using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Dtos
{
    public class CreateGameRequestDto
    {
        public string Codigo { get; init; } = string.Empty;
        public DateOnly Data { get; init; }
        public TimeOnly HoraInicio { get; init; }
        public string EquipaCasa { get; init; } = string.Empty;
        public string EquipaFora { get; init; } = string.Empty;
        public int GolosCasa { get; init; }
        public int GolosFora { get; init; }
        public int Estado { get; init; }
    }
}

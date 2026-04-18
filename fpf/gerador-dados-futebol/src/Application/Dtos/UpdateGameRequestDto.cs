using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Dtos
{
    public class UpdateGameRequestDto
    {
        public int Estado { get; init; }
        public int GolosCasa { get; init; }
        public int GolosFora { get; init; }
    }
}

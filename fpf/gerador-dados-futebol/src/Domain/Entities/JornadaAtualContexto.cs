using GeradorDadosFutebol.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Domain.Entities
{
    public class JornadaAtualContexto
    {
        public Jornada? Jornada { get; private set; }
        public EstadoJornada Estado { get; private set; } = EstadoJornada.NaoGerada;

        public int? MinutoAtual { get; private set; }
        public int? AnoJornada  { get; private set; }

        public void Definir(Jornada jornada, int? ano = null)
        {
            Jornada    = jornada;
            AnoJornada = ano;
            Estado     = EstadoJornada.Gerada;
        }

        public void MarcarComoPublicada()
        {
            Estado = EstadoJornada.Publicada;
        }

        public void MarcarComoSimulada()
        {
            Estado = EstadoJornada.Simulada;
        }

        public void Limpar()
        {
            Jornada    = null;
            AnoJornada = null;
            Estado     = EstadoJornada.NaoGerada;
        }

        public void AtualizarMinuto(int minuto)
        {
            MinutoAtual = minuto;
        }
    }
}

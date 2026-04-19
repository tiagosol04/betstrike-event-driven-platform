using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Domain.Entities
{
    public class Jornada
    {
        public int Numero { get; }
        public IReadOnlyCollection<Jogo> Jogos { get; }

        public Jornada(int numero, IReadOnlyCollection<Jogo> jogos)
        {
            if (numero <= 0)
                throw new ArgumentException("Número da jornada inválido.", nameof(numero));

            if (jogos is null || jogos.Count == 0)
                throw new ArgumentException("A jornada deve ter jogos.", nameof(jogos));

            if (jogos.Count != 9)
                throw new ArgumentException("Uma jornada deve ter exatamente 9 jogos.");

            Numero = numero;
            Jogos = jogos;
        }
    }
}

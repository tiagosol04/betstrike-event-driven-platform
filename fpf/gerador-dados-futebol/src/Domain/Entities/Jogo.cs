using GeradorDadosFutebol.Domain.Enums;
using GeradorDadosFutebol.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Domain.Entities
{
    public class Jogo
    {
    public string Codigo { get; }
        public int NumeroJornada { get; }
        public DateOnly Data { get; }
        public TimeOnly HoraInicio { get; }

        public Equipa EquipaCasa { get; }
        public Equipa EquipaFora { get; }

        public int GolosCasa { get; private set; }
        public int GolosFora { get; private set; }

        public EstadoJogo Estado { get; private set; }

        public Jogo(
            string codigo,
            int numeroJornada,
            DateOnly data,
            TimeOnly horaInicio,
            Equipa equipaCasa,
            Equipa equipaFora)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                throw new ArgumentException("Código do jogo é obrigatório.", nameof(codigo));

            if (equipaCasa is null || equipaFora is null)
                throw new ArgumentNullException("Equipas são obrigatórias.");

            if (equipaCasa.Id == equipaFora.Id)
                throw new ArgumentException("Uma equipa não pode jogar contra si própria.");

            Codigo = codigo;
            NumeroJornada = numeroJornada;
            Data = data;
            HoraInicio = horaInicio;
            EquipaCasa = equipaCasa;
            EquipaFora = equipaFora;

            GolosCasa = 0;
            GolosFora = 0;
            Estado = EstadoJogo.Agendado;
        }

        public void Iniciar()
        {
            if (Estado != EstadoJogo.Agendado)
                throw new InvalidOperationException("Só é possível iniciar um jogo agendado.");

            Estado = EstadoJogo.EmCurso;
        }

        public void MarcarGoloCasa()
        {
            if (Estado != EstadoJogo.EmCurso)
                throw new InvalidOperationException("Jogo não está em curso.");

            GolosCasa++;
        }

        public void MarcarGoloFora()
        {
            if (Estado != EstadoJogo.EmCurso)
                throw new InvalidOperationException("Jogo não está em curso.");

            GolosFora++;
        }

        public void Finalizar()
        {
            if (Estado != EstadoJogo.EmCurso)
                throw new InvalidOperationException("Só é possível finalizar um jogo em curso.");

            Estado = EstadoJogo.Finalizado;
        }
    }
}

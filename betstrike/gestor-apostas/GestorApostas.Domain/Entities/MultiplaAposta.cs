using GestorApostas.Domain.Enums;

namespace GestorApostas.Domain.Entities
{
    public class MultiplaAposta
    {
        public int            Id              { get; set; }
        public int            UtilizadorId    { get; set; }
        public decimal        ValorApostado   { get; set; }
        public decimal        OddCombinada    { get; set; }
        public decimal        PremioPotencial { get; set; }
        public EstadoAposta   Estado          { get; set; } = EstadoAposta.Pendente;
        public DateTime       DataHora        { get; set; }
        public List<MultiplaSelecao> Selecoes { get; set; } = new();
    }
}

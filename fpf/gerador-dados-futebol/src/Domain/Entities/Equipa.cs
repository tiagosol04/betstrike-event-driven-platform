using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Domain.Entities
{
    public class Equipa
    {
        public int Id { get; }
        public String Nome { get; }

        public Equipa(int Id, String Nome)
        {
            if (string.IsNullOrWhiteSpace(Nome))
                throw new ArgumentException("Nome da equipa é obrigatório", nameof(Nome));

            this.Id = Id;
            this.Nome = Nome;
        }
    }
}

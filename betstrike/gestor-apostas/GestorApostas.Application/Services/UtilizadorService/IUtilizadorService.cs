using GestorApostas.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GestorApostas.Application.Services.UtilizadorService
{
    public interface IUtilizadorService
    {
        Task<int> CriarAsync(string nome, string email);
        Task<Utilizador> ObterPorIdAsync(int id);
    }
}

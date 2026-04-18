using GestorApostas.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace GestorApostas.Application.Services.ResultadoService
{
    public interface IResultadoService
    {
        Task<int> InserirResultadoAsync(string codigoJogo, int golosCasa, int golosFora);
        Task<Resultado> ObterPorCodigoJogoAsync(string codigoJogo);
    }
}

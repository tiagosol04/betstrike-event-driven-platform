using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace GestorApostas.Application.Services.ApostaService
{
    public interface IApostaService
    {
        Task<int> RegistarApostaAsync(Aposta aposta);
        Task CancelarApostaAsync(int apostaId);
        Task<Aposta> ObterPorIdAsync(int id);
        Task<IEnumerable<Aposta>> ListarAsync(int? utilizadorId, string? codigoJogo, EstadoAposta? estado, DateTime? dataInicio, DateTime? dataFim);
    }
}

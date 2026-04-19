using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace GestorApostas.Application.Services.JogoService
{
    public interface IJogoService
    {
        Task<int> InserirJogoAsync(Jogo jogo);
        Task AtualizarEstadoResultadoAsync(string codigoJogo, EstadoJogo novoEstado, int? golosCasa, int? golosFora);
        Task<Jogo> ObterPorCodigoAsync(string codigoJogo);
        Task<IEnumerable<Jogo>> ListarAsync(DateTime? data, EstadoJogo? estado, string? competicao);
        Task RemoverAsync(string codigoJogo);
    }
}

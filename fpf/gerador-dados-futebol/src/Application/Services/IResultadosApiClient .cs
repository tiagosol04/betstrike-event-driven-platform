using GeradorDadosFutebol.Application.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace GeradorDadosFutebol.Application.Services
{
    //public interface IResultadosApiClient
    //{
    //    Task CriarJogoAsync(object request, CancellationToken cancellationToken);

    //    Task AtualizarJogoAsync(string codigoJogo, UpdateGameRequestDto request, CancellationToken cancellationToken);
    //}

    public interface IResultadosApiClient
    {
        Task CriarJogoAsync(
            CreateGameRequestDto request, 
            CancellationToken cancellationToken);

        Task AtualizarJogoAsync(
            string codigoJogo, 
            UpdateGameRequestDto request, 
            CancellationToken cancellationToken);
    }
}

using GestorApostas.Application.IRepository;
using System;
using System.Collections.Generic;
using System.Text;

namespace GestorApostas.Application.Services.EstatisticaService
{
    public interface IEstatisticaService
    {
        Task<EstatisticasJogo> ObterEstatisticasJogoAsync(string codigoJogo);
        Task<EstatisticasCompeticao> ObterEstatisticasCompeticaoAsync(string competicao);
    }
}

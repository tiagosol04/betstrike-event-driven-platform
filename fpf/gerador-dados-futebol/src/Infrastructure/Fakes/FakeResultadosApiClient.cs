using GeradorDadosFutebol.Application;
using GeradorDadosFutebol.Application.Dtos;
using GeradorDadosFutebol.Application.Services;

namespace GeradorDadosFutebol.Infrastructure.Fakes;

public class FakeResultadosApiClient 
    //: IResultadosApiClient
{
    //public Task CriarJogoAsync(CreateGameRequestDto request, CancellationToken cancellationToken)
    //{
    //    Console.WriteLine(
    //        $"{request.Codigo} | {request.Data:yyyy-MM-dd} {request.HoraInicio} | " +
    //        $"{request.EquipaCasa} vs {request.EquipaFora} | Estado={request.Estado}");

    //    return Task.CompletedTask;
    //}

    //public Task AtualizarJogoAsync(string codigoJogo, UpdateGameRequestDto request, CancellationToken cancellationToken)
    //{
    //    Console.WriteLine(
    //        $"[FAKE API][PUT] {codigoJogo} | Estado={request.Estado} | " +
    //        $"Marcador={request.GolosCasa}-{request.GolosFora}");

    //    return Task.CompletedTask;
    //}
}
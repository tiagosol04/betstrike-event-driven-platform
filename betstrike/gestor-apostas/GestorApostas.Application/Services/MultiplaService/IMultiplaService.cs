using GestorApostas.Domain.Entities;
using GestorApostas.Domain.Enums;

namespace GestorApostas.Application.Services.MultiplaService
{
    public interface IMultiplaService
    {
        Task<int> RegistarMultiplaAsync(MultiplaAposta multipla);
        Task<IEnumerable<MultiplaAposta>> ListarPorUtilizadorAsync(int utilizadorId);
        Task ResolverMultiplasParaJogoAsync(string codigoJogo, EstadoJogo novoEstado, int? golosCasa, int? golosFora);
    }
}

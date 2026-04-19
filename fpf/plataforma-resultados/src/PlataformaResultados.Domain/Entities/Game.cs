using PlataformaResultados.Domain.Enums;
using PlataformaResultados.Domain.Exceptions;

namespace PlataformaResultados.Domain.Entities;

public class Game
{
    public int Id { get; private set; }

    public string CodigoJogo { get; private set; } = null!;

    public DateOnly DataJogo { get; private set; }

    public TimeOnly HoraInicio { get; private set; }

    public string EquipaCasa { get; private set; } = null!;

    public string EquipaFora { get; private set; } = null!;

    public int GolosCasa { get; private set; }

    public int GolosFora { get; private set; }

    public GameStatus Estado { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    private Game()
    {
    }

    private Game(
        string codigoJogo,
        DateOnly dataJogo,
        TimeOnly horaInicio,
        string equipaCasa,
        string equipaFora,
        GameStatus estado)
    {
        ValidateBaseData(codigoJogo, equipaCasa, equipaFora);

        if (estado is GameStatus.Finalizado or GameStatus.Cancelado or GameStatus.Adiado)
        {
            throw new InvalidGameDataException(
                "Um jogo novo não pode ser criado já em estado terminal.");
        }

        CodigoJogo = codigoJogo.Trim();
        DataJogo = dataJogo;
        HoraInicio = horaInicio;
        EquipaCasa = equipaCasa.Trim();
        EquipaFora = equipaFora.Trim();
        Estado = estado;
        GolosCasa = 0;
        GolosFora = 0;
        CreatedAtUtc = DateTime.UtcNow;
        UpdatedAtUtc = DateTime.UtcNow;
    }

    public static Game Create(
        string codigoJogo,
        DateOnly dataJogo,
        TimeOnly horaInicio,
        string equipaCasa,
        string equipaFora,
        GameStatus estado = GameStatus.Agendado)
    {
        return new Game(codigoJogo, dataJogo, horaInicio, equipaCasa, equipaFora, estado);
    }

    public void ChangeStatus(GameStatus novoEstado)
    {
        if (Estado == novoEstado)
        {
            Touch();
            return;
        }

        if (!IsValidTransition(Estado, novoEstado))
        {
            throw new InvalidGameStateTransitionException(
                $"Transição inválida de '{Estado}' para '{novoEstado}'.");
        }

        Estado = novoEstado;
        Touch();
    }

    public void UpdateScore(int golosCasa, int golosFora)
    {
        ValidateGoals(golosCasa, golosFora);

        if (Estado is GameStatus.Finalizado or GameStatus.Cancelado or GameStatus.Adiado)
        {
            throw new InvalidGameDataException(
                "Não é permitido atualizar o marcador de um jogo em estado terminal.");
        }

        if (golosCasa < GolosCasa || golosFora < GolosFora)
        {
            throw new InvalidGameDataException(
                "O marcador não pode regredir.");
        }

        GolosCasa = golosCasa;
        GolosFora = golosFora;
        Touch();
    }

    public void UpdateStatusAndScore(GameStatus novoEstado, int golosCasa, int golosFora)
    {
        ValidateGoals(golosCasa, golosFora);

        if (Estado != novoEstado)
        {
            if (!IsValidTransition(Estado, novoEstado))
            {
                throw new InvalidGameStateTransitionException(
                    $"Transição inválida de '{Estado}' para '{novoEstado}'.");
            }
        }

        if (golosCasa < GolosCasa || golosFora < GolosFora)
        {
            throw new InvalidGameDataException(
                "O marcador não pode regredir.");
        }

        if (Estado is GameStatus.Cancelado or GameStatus.Adiado)
        {
            throw new InvalidGameDataException(
                "Não é permitido atualizar um jogo cancelado ou adiado.");
        }

        Estado = novoEstado;
        GolosCasa = golosCasa;
        GolosFora = golosFora;
        Touch();
    }

    public void EnsureCanBeDeleted()
    {
        if (Estado != GameStatus.Agendado)
        {
            throw new GameCannotBeDeletedException(
                "Só jogos no estado Agendado podem ser removidos.");
        }
    }

    private static void ValidateBaseData(
        string codigoJogo,
        string equipaCasa,
        string equipaFora)
    {
        if (string.IsNullOrWhiteSpace(codigoJogo))
        {
            throw new InvalidGameDataException("O código do jogo é obrigatório.");
        }

        if (string.IsNullOrWhiteSpace(equipaCasa))
        {
            throw new InvalidGameDataException("A equipa da casa é obrigatória.");
        }

        if (string.IsNullOrWhiteSpace(equipaFora))
        {
            throw new InvalidGameDataException("A equipa de fora é obrigatória.");
        }

        if (equipaCasa.Trim().Equals(equipaFora.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidGameDataException(
                "A equipa da casa e a equipa de fora não podem ser iguais.");
        }
    }

    private static void ValidateGoals(int golosCasa, int golosFora)
    {
        if (golosCasa < 0 || golosFora < 0)
        {
            throw new InvalidGameDataException(
                "Os golos não podem ser negativos.");
        }
    }

    private static bool IsValidTransition(GameStatus estadoAtual, GameStatus novoEstado)
    {
        return estadoAtual switch
        {
            GameStatus.Agendado => novoEstado is GameStatus.EmCurso
                or GameStatus.Cancelado
                or GameStatus.Adiado,

            GameStatus.EmCurso => novoEstado is GameStatus.EmCurso
                or GameStatus.Finalizado,

            GameStatus.Finalizado => false,
            GameStatus.Cancelado => false,
            GameStatus.Adiado => false,
            _ => false
        };
    }

    private void Touch()
    {
        UpdatedAtUtc = DateTime.UtcNow;
    }
}
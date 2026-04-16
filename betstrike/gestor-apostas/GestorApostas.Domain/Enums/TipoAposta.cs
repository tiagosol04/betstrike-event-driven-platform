namespace GestorApostas.Domain.Enums
{
    /// <summary>
    /// Tipos de aposta no mercado clássico 1X2 do futebol.
    /// Resolvidos com base no resultado final dos 90 minutos.
    /// 
    /// Nota: usamos string "1", "X", "2" nos DTOs/BD.
    /// Este enum serve para lógica interna e validação.
    /// </summary>
    public enum TipoAposta
    {
        /// <summary>Vitória da equipa da casa</summary>
        VitoriaCasa = 1,

        /// <summary>Empate</summary>
        Empate = 0,

        /// <summary>Vitória da equipa visitante</summary>
        VitoriaFora = 2
    }

    /// <summary>
    /// Helper para converter entre a representação string "1"/"X"/"2" e o enum.
    /// </summary>
    public static class TipoApostaExtensions
    {
        public static TipoAposta FromString(string tipo)
        {
            return tipo.ToUpper() switch
            {
                "1" => TipoAposta.VitoriaCasa,
                "X" => TipoAposta.Empate,
                "2" => TipoAposta.VitoriaFora,
                _ => throw new ArgumentException($"Tipo de aposta inválido: '{tipo}'. Valores aceites: 1, X, 2")
            };
        }

        public static string ToDisplayString(this TipoAposta tipo)
        {
            return tipo switch
            {
                TipoAposta.VitoriaCasa => "1",
                TipoAposta.Empate => "X",
                TipoAposta.VitoriaFora => "2",
                _ => throw new ArgumentException($"Tipo de aposta desconhecido: {tipo}")
            };
        }
    }
}

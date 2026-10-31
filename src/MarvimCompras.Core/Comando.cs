namespace MarvimCompras.Core;

/// <summary>Um texto que começa com `/`: o nome do comando e o que vem depois dele.</summary>
public sealed record Comando(string Nome, string Argumentos)
{
    /// <summary>Lê `/Nome@NomeDoBot resto`; devolve null se o texto não é um comando.</summary>
    public static Comando? Ler(string texto)
    {
        texto = texto.Trim();
        if (texto.Length < 2 || texto[0] != '/')
            return null;

        var fim = texto.IndexOfAny([' ', '\n', '\r', '\t']);
        var token = fim < 0 ? texto[1..] : texto[1..fim];
        var argumentos = fim < 0 ? "" : texto[fim..].Trim();

        var arroba = token.IndexOf('@');
        if (arroba >= 0)
            token = token[..arroba];

        return new Comando(token.ToLowerInvariant(), argumentos);
    }
}

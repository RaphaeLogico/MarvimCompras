using System.Text.RegularExpressions;

namespace MarvimCompras.Core;

/// <summary>Como o texto de uma mensagem vira Itens.</summary>
public static partial class TextoDeItens
{
    /// <summary>Divide por vírgula, quebra de linha e pela palavra "e" isolada; descarta partes vazias.</summary>
    public static IReadOnlyList<string> Dividir(string texto) =>
        Separadores().Split(texto)
            .Select(parte => EspacosRepetidos().Replace(parte.Trim(), " "))
            .Where(parte => parte.Length > 0)
            .ToList();

    /// <summary>A forma usada para reconhecer um Item repetido: minúsculas e espaços colapsados, acentos mantidos.</summary>
    public static string Normalizar(string item) =>
        EspacosRepetidos().Replace(item.Trim(), " ").ToLowerInvariant();

    [GeneratedRegex(@",|\r?\n|\s+e\s+", RegexOptions.IgnoreCase)]
    private static partial Regex Separadores();

    [GeneratedRegex(@"\s+")]
    private static partial Regex EspacosRepetidos();
}

using System.Text.RegularExpressions;

namespace MarvimCompras.Core;

/// <summary>Como o texto de uma mensagem vira Itens.</summary>
public static partial class TextoDeItens
{
    /// <summary>
    /// Divide por vírgula, quebra de linha e pela palavra "e" isolada; descarta partes vazias e as repetidas
    /// dentro da mesma mensagem. O texto de cada Item fica como foi escrito, só sem espaços nas pontas.
    /// </summary>
    public static IReadOnlyList<string> Dividir(string texto) =>
        Separadores().Split(texto)
            .Select(parte => parte.Trim())
            .Where(parte => parte.Length > 0)
            .DistinctBy(Normalizar)
            .ToList();

    /// <summary>A forma usada para reconhecer um Item repetido: minúsculas e espaços colapsados, acentos mantidos.</summary>
    public static string Normalizar(string item) =>
        EspacosRepetidos().Replace(item.Trim(), " ").ToLowerInvariant();

    [GeneratedRegex(@",|\r?\n|\s+e\s+", RegexOptions.IgnoreCase)]
    private static partial Regex Separadores();

    [GeneratedRegex(@"\s+")]
    private static partial Regex EspacosRepetidos();
}

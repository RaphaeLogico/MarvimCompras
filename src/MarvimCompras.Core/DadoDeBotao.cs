namespace MarvimCompras.Core;

/// <summary>
/// O dado que viaja num botão e volta no toque: uma ação curta e ids separados por `:`
/// (por exemplo `buy:12:345`), sempre bem abaixo do limite de 64 bytes do Telegram.
/// </summary>
public sealed record DadoDeBotao(string Acao, IReadOnlyList<int> Ids)
{
    public const string Comprar = "buy";
    public const string Remover = "del";
    public const string Abrir = "open";
    public const string ConfirmarApagar = "rmok";
    public const string CancelarApagar = "rmno";
    public const string Escolher = "pick";
    public const string NovaLista = "new";

    public static string Escrever(string acao, params int[] ids) =>
        string.Join(':', [acao, .. ids.Select(id => id.ToString())]);

    /// <summary>Devolve null se o dado não tem o formato esperado.</summary>
    public static DadoDeBotao? Ler(string dado)
    {
        var partes = dado.Split(':');
        var ids = new List<int>();
        foreach (var parte in partes.Skip(1))
        {
            if (!int.TryParse(parte, out var id))
                return null;
            ids.Add(id);
        }
        return new DadoDeBotao(partes[0], ids);
    }
}

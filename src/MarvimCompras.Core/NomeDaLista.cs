using System.Text.RegularExpressions;

namespace MarvimCompras.Core;

/// <summary>O identificador de uma Lista de Compras, como aparece no comando (`/papelaria`).</summary>
public sealed partial record NomeDaLista
{
    /// <summary>Os comandos do próprio bot, que nunca viram listas.</summary>
    public static readonly IReadOnlySet<string> Reservados = new HashSet<string> { "start", "help", "listas", "apagar" };

    public static readonly string Regras =
        "O nome da lista precisa começar com letra e ter só letras minúsculas sem acento, números e _, até 32 caracteres. " +
        $"Os nomes {string.Join(", ", Reservados)} são do próprio bot.";

    public string Valor { get; }

    private NomeDaLista(string valor) => Valor = valor;

    /// <summary>Devolve null se o nome não segue as regras ou é reservado.</summary>
    public static NomeDaLista? Tentar(string texto)
    {
        var valor = texto.Trim().ToLowerInvariant();
        return Formato().IsMatch(valor) && !Reservados.Contains(valor) ? new NomeDaLista(valor) : null;
    }

    public override string ToString() => Valor;

    [GeneratedRegex("^[a-z][a-z0-9_]{0,31}$")]
    private static partial Regex Formato();
}

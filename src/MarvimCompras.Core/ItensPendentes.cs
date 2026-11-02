using System.Collections.Concurrent;

namespace MarvimCompras.Core;

/// <summary>
/// Itens que chegaram sem Lista de Compras e esperam o usuário escolher uma, um conjunto por chat.
/// Fica só em memória: um reinício do bot perde o que estava esperando.
/// </summary>
public class ItensPendentes
{
    /// <param name="Numero">Vai nos botões da pergunta, para um toque numa pergunta antiga não pegar Itens mais novos.</param>
    /// <param name="AguardandoNome">O usuário tocou em "Nova lista" e a próxima mensagem é o Nome da Lista.</param>
    public sealed record Pendente(int Numero, IReadOnlyList<string> Itens, bool AguardandoNome = false);

    private readonly ConcurrentDictionary<long, Pendente> _porChat = new();
    private int _ultimoNumero;

    /// <summary>Guarda os Itens do chat, substituindo o que estava esperando.</summary>
    public Pendente Guardar(long chatId, IReadOnlyList<string> itens) =>
        _porChat[chatId] = new Pendente(Interlocked.Increment(ref _ultimoNumero), itens);

    public Pendente? Ver(long chatId) => _porChat.GetValueOrDefault(chatId);

    /// <summary>Passa a esperar o Nome da Lista; null se a pergunta de número <paramref name="numero"/> não é a atual.</summary>
    public Pendente? AguardarNome(long chatId, int numero) =>
        Ver(chatId) is { } pendente && pendente.Numero == numero
            ? _porChat[chatId] = pendente with { AguardandoNome = true }
            : null;

    public void Descartar(long chatId) => _porChat.TryRemove(chatId, out _);
}

using System.Collections.Concurrent;

namespace MarvimCompras.Core;

/// <summary>
/// Itens que chegaram sem Lista de Compras e esperam o usuário escolher uma, um por chat.
/// Fica só em memória: um reinício do bot perde o que estava esperando.
/// </summary>
public class TextosPendentes
{
    /// <param name="AguardandoNome">O usuário tocou em "Nova lista" e a próxima mensagem é o Nome da Lista.</param>
    public sealed record Pendente(IReadOnlyList<string> Itens, bool AguardandoNome = false);

    private readonly ConcurrentDictionary<long, Pendente> _porChat = new();

    /// <summary>Guarda os Itens do chat, substituindo o que estava esperando.</summary>
    public void Guardar(long chatId, IReadOnlyList<string> itens) => _porChat[chatId] = new Pendente(itens);

    public Pendente? Ver(long chatId) => _porChat.GetValueOrDefault(chatId);

    public void AguardarNome(long chatId, Pendente pendente) =>
        _porChat[chatId] = pendente with { AguardandoNome = true };

    public Pendente? Retirar(long chatId) => _porChat.TryRemove(chatId, out var pendente) ? pendente : null;
}

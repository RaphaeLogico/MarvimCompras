using System.Reflection;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace MarvimCompras.Tests;

/// <summary>
/// Um <see cref="ITelegramBotClient"/> que guarda as requisições em vez de falar com o Telegram.
/// Não é <c>sealed</c> porque o <see cref="DispatchProxy"/> cria uma subclasse dele.
/// </summary>
public class TelegramFalso : DispatchProxy
{
    private readonly List<object> _requisicoes = [];

    public IReadOnlyList<object> Requisicoes => _requisicoes;

    /// <summary>A falha de cada requisição; null para responder normalmente.</summary>
    public Func<object, Exception?> Falha { get; set; } = _ => null;

    public static (ITelegramBotClient Cliente, TelegramFalso Falso) Criar()
    {
        var cliente = Create<ITelegramBotClient, TelegramFalso>();
        return (cliente, (TelegramFalso)(object)cliente);
    }

    protected override object? Invoke(MethodInfo? metodo, object?[]? args)
    {
        if (metodo is not { Name: "SendRequest" } || args is not [{ } requisicao, ..])
            throw new NotSupportedException($"O Telegram falso não implementa {metodo?.Name}.");

        _requisicoes.Add(requisicao);
        return typeof(TelegramFalso).GetMethod(nameof(Responder), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(metodo.ReturnType.GetGenericArguments()[0])
            .Invoke(null, [Falha(requisicao)]);
    }

    private static Task<T> Responder<T>(Exception? falha)
    {
        if (falha is not null)
            return Task.FromException<T>(falha);

        object resposta = typeof(T) == typeof(bool) ? true : new Message();
        return Task.FromResult((T)resposta);
    }
}

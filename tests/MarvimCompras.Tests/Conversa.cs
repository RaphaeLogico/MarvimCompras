using MarvimCompras.Core;
using MarvimCompras.Data;
using Microsoft.EntityFrameworkCore;

namespace MarvimCompras.Tests;

/// <summary>
/// Base dos testes dirigidos por conversa: manda uma mensagem ao Bot de Compras e olha a resposta.
/// Cada mensagem usa um DbContext novo, como no bot de verdade, então nada passa de uma para a outra sem ir ao banco.
/// </summary>
[Collection(ColecaoComBanco.Nome)]
public abstract class Conversa(BancoDeTeste banco) : IAsyncLifetime
{
    protected const long Chat = 42;

    private ItensPendentes _pendentes = new();

    protected BancoDeTeste Banco { get; } = banco;

    public Task InitializeAsync() => Banco.EsvaziarAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    protected async Task<Resposta> Mandar(string texto, long chat = Chat) =>
        await Tratar(new MensagemDeTexto(chat, texto)) ?? throw new InvalidOperationException("O bot não respondeu.");

    /// <summary>Toca no botão com esse texto, que precisa ser o único da resposta.</summary>
    protected async Task<Resposta> Tocar(Resposta mostrada, string textoDoBotao, long chat = Chat) =>
        await TocarDado(Botoes(mostrada).Single(b => b.Texto == textoDoBotao).Dado, chat)
        ?? throw new InvalidOperationException("O bot não respondeu.");

    /// <summary>Toca no 🗑 que fica na mesma linha do Item.</summary>
    protected async Task<Resposta> Remover(Resposta mostrada, string item) =>
        await TocarDado(mostrada.Botoes!.Single(linha => linha[0].Texto == $"✅ {item}")[1].Dado)
        ?? throw new InvalidOperationException("O bot não respondeu.");

    protected Task<Resposta?> TocarDado(string dado, long chat = Chat) => Tratar(new ToqueEmBotao(chat, dado));

    protected async Task<Resposta?> Tratar(MensagemDeEntrada mensagem)
    {
        await using var db = Banco.NovoContexto();
        return await new BotDeCompras(db, _pendentes).TratarAsync(mensagem);
    }

    protected async Task<IReadOnlyList<ComandoDoMenu>> Menu()
    {
        await using var db = Banco.NovoContexto();
        return await new BotDeCompras(db, _pendentes).MenuAsync();
    }

    /// <summary>O que estava esperando em memória se perde; o banco fica.</summary>
    protected void ReiniciarBot() => _pendentes = new ItensPendentes();

    protected static IEnumerable<Botao> Botoes(Resposta resposta) => (resposta.Botoes ?? []).SelectMany(linha => linha);

    /// <summary>Os Itens que a mensagem mostra, na ordem, lidos dos botões ✅.</summary>
    protected static IReadOnlyList<string> ItensMostrados(Resposta resposta) =>
        [.. Botoes(resposta).Where(b => b.Texto.StartsWith("✅ ")).Select(b => b.Texto[2..])];

    protected async Task<IReadOnlyList<string>> ListasNoBanco()
    {
        await using var db = Banco.NovoContexto();
        return await db.Listas.OrderBy(l => l.Nome).Select(l => l.Nome).ToListAsync();
    }

    protected async Task<IReadOnlyList<Item>> ItensNoBanco()
    {
        await using var db = Banco.NovoContexto();
        return await db.Itens.AsNoTracking().OrderBy(i => i.Id).ToListAsync();
    }
}

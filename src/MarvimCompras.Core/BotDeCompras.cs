using MarvimCompras.Data;
using Microsoft.EntityFrameworkCore;

namespace MarvimCompras.Core;

/// <summary>
/// O núcleo do bot: recebe uma mensagem de entrada e devolve a resposta. Não conhece o Telegram,
/// então qualquer canal (inclusive a futura transcrição de áudio) entra por aqui.
/// </summary>
public class BotDeCompras(ComprasDbContext db)
{
    public const string Ajuda = """
        🛒 MarvimCompras

        Cada Lista de Compras nasce da própria mensagem: o comando é o nome da lista.

        • /papelaria cola, caderno e lápis → cria a lista "papelaria" (se ainda não existir) e adiciona os três itens
        • /papelaria → mostra o que falta comprar
        • /listas → mostra todas as listas
        • /apagar papelaria → apaga a lista

        Nomes de lista: só letras minúsculas sem acento, números e _, começando por letra.
        """;

    public const string NaoSuportada = "Por enquanto só entendo mensagens de texto. Veja /help.";

    private const string NaoSeiAinda = "Ainda não sei fazer isso. Veja /help.";

    public async Task<Resposta?> TratarAsync(MensagemDeEntrada mensagem, CancellationToken ct = default) =>
        mensagem switch
        {
            MensagemNaoSuportada => new Resposta(NaoSuportada),
            MensagemDeTexto texto => await TratarTextoAsync(texto, ct),
            _ => null,
        };

    private async Task<Resposta> TratarTextoAsync(MensagemDeTexto mensagem, CancellationToken ct)
    {
        if (Comando.Ler(mensagem.Texto) is not { } comando)
            return new Resposta(NaoSeiAinda);

        switch (comando.Nome)
        {
            case "start" or "help":
                return new Resposta(Ajuda);
            case "listas" or "apagar":
                return new Resposta(NaoSeiAinda);
        }

        if (NomeDaLista.Tentar(comando.Nome) is not { } nome)
            return new Resposta($"\"{comando.Nome}\" não serve como nome de lista. {NomeDaLista.Regras}");

        var itens = TextoDeItens.Dividir(comando.Argumentos);
        if (itens.Count == 0)
            return new Resposta($"Para adicionar itens: /{nome} cola, caderno e lápis");

        return await AdicionarAsync(nome, itens, ct);
    }

    /// <summary>Cria a Lista de Compras se ainda não existir e adiciona os Itens que não estão pendentes nela.</summary>
    private async Task<Resposta> AdicionarAsync(NomeDaLista nome, IReadOnlyList<string> itens, CancellationToken ct)
    {
        var agora = DateTimeOffset.UtcNow;
        var lista = await db.Listas
            .Include(l => l.Itens.Where(i => i.Estado == EstadoItem.Pendente))
            .SingleOrDefaultAsync(l => l.Nome == nome.Valor, ct);

        var nova = lista is null;
        lista ??= db.Listas.Add(new ListaDeCompras { Nome = nome.Valor, CriadaEm = agora }).Entity;

        var pendentes = lista.Itens.Select(i => i.TextoNormalizado).ToHashSet();
        var adicionados = new List<string>();
        var ignorados = new List<string>();

        foreach (var texto in itens)
        {
            var normalizado = TextoDeItens.Normalizar(texto);
            if (!pendentes.Add(normalizado))
            {
                ignorados.Add(texto);
                continue;
            }

            lista.Itens.Add(new Item { Texto = texto, TextoNormalizado = normalizado, CriadoEm = agora });
            adicionados.Add(texto);
        }

        await db.SaveChangesAsync(ct);

        var linhas = new List<string> { nova ? $"🛒 Lista nova: {nome}" : $"🛒 {nome}" };
        if (adicionados.Count > 0)
            linhas.Add($"✅ Adicionados: {string.Join(", ", adicionados)}");
        if (ignorados.Count > 0)
            linhas.Add($"↩️ Já estavam na lista: {string.Join(", ", ignorados)}");
        return new Resposta(string.Join('\n', linhas));
    }
}

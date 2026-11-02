using MarvimCompras.Data;
using Microsoft.EntityFrameworkCore;

namespace MarvimCompras.Core;

/// <summary>
/// O núcleo do bot: recebe uma mensagem de entrada e devolve a resposta. Não conhece o Telegram,
/// então qualquer canal (inclusive a futura transcrição de áudio) entra por aqui.
/// </summary>
public class BotDeCompras(ComprasDbContext db, ItensPendentes pendentes)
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

    /// <summary>Toque numa pergunta de "em qual lista?" que já não vale: o bot reiniciou ou chegou um texto mais novo.</summary>
    private static readonly Resposta PerguntaVencida = new(
        "Essa pergunta não vale mais (chegou um texto mais novo ou o bot reiniciou). Mande de novo.",
        Botoes: [], EditarAnterior: true);

    /// <summary>Toque num botão de uma lista que foi apagada depois: substitui a mensagem tocada.</summary>
    private static readonly Resposta ListaApagada = new("Essa lista não existe mais.", EditarAnterior: true);

    public async Task<Resposta?> TratarAsync(MensagemDeEntrada mensagem, CancellationToken ct = default) =>
        mensagem switch
        {
            MensagemNaoSuportada => new Resposta(NaoSuportada),
            MensagemDeTexto texto => await TratarTextoAsync(texto, ct),
            ToqueEmBotao toque => await TratarToqueAsync(toque, ct),
            _ => null,
        };

    private async Task<Resposta?> TratarToqueAsync(ToqueEmBotao toque, CancellationToken ct)
    {
        switch (DadoDeBotao.Ler(toque.Dado))
        {
            case { Acao: DadoDeBotao.Comprar, Ids: [var listaId, var itemId] }:
                // Num botão antigo (Item já comprado ou removido) nada muda: a mensagem só é redesenhada.
                await db.Itens
                    .Where(i => i.Id == itemId && i.ListaId == listaId && i.Estado == EstadoItem.Pendente)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(i => i.Estado, EstadoItem.Comprado)
                        .SetProperty(i => i.CompradoEm, DateTimeOffset.UtcNow), ct);
                return await RedesenharAsync(listaId, ct);

            case { Acao: DadoDeBotao.Remover, Ids: [var listaId, var itemId] }:
                await db.Itens
                    .Where(i => i.Id == itemId && i.ListaId == listaId && i.Estado == EstadoItem.Pendente)
                    .ExecuteDeleteAsync(ct);
                return await RedesenharAsync(listaId, ct);

            case { Acao: DadoDeBotao.Abrir, Ids: [var listaId] }:
                // Abre como `/nome`, numa mensagem nova, para o `/listas` continuar à mão para abrir outra.
                return await ListasComPendentes().SingleOrDefaultAsync(l => l.Id == listaId, ct) is { } lista
                    ? Mostrar(lista)
                    : ListaApagada;

            case { Acao: DadoDeBotao.ConfirmarApagar, Ids: [var listaId] }:
                return await ApagarAsync(listaId, ct);

            case { Acao: DadoDeBotao.CancelarApagar }:
                return new Resposta("Nada foi apagado.", EditarAnterior: true);

            case { Acao: DadoDeBotao.Escolher, Ids: [var listaId, var numero] }:
                return await AdicionarPendentesAsync(toque.ChatId, listaId, numero, ct);

            case { Acao: DadoDeBotao.NovaLista, Ids: [var numero] }:
                if (pendentes.AguardarNome(toque.ChatId, numero) is not { } pendente)
                    return PerguntaVencida;
                return new Resposta(
                    $"Qual o nome da nova lista para {string.Join(", ", pendente.Itens)}? Ex.: mercado",
                    Botoes: [], EditarAnterior: true);

            default:
                return null;
        }
    }

    /// <summary>O Telegram aceita até 100 comandos no menu.</summary>
    private const int LimiteDoMenu = 100;

    private static readonly IReadOnlyList<ComandoDoMenu> ComandosFixos =
    [
        new("listas", "Mostra todas as listas"),
        new("apagar", "Apaga uma lista: /apagar nome"),
        new("help", "Como usar o bot"),
    ];

    /// <summary>O menu de comandos: os fixos e depois cada Lista de Compras, em ordem alfabética.</summary>
    public async Task<IReadOnlyList<ComandoDoMenu>> MenuAsync(CancellationToken ct = default)
    {
        var nomes = await db.Listas
            .OrderBy(l => l.Nome)
            .Select(l => l.Nome)
            .Take(LimiteDoMenu - ComandosFixos.Count)
            .ToListAsync(ct);
        return [.. ComandosFixos, .. nomes.Select(nome => new ComandoDoMenu(nome, "Lista de Compras"))];
    }

    /// <summary>`/apagar nome`: só pergunta; a Lista de Compras é apagada no toque em "Apagar".</summary>
    private async Task<Resposta> PedirParaApagarAsync(string argumentos, CancellationToken ct)
    {
        if (argumentos.Length == 0)
            return new Resposta("Diga qual lista apagar: /apagar papelaria");

        var nome = NomeDaLista.Tentar(argumentos)?.Valor;
        var lista = nome is null ? null : await db.Listas
            .Where(l => l.Nome == nome)
            .Select(l => new { l.Id, l.Nome, QtdItens = l.Itens.Count })
            .SingleOrDefaultAsync(ct);
        if (lista is null)
            return new Resposta($"A lista \"{argumentos}\" não existe. Veja /listas.");

        return new Resposta(
            $"Apagar a lista {lista.Nome} e os {lista.QtdItens} item(ns) dela, pendentes e comprados?",
            [[
                new Botao("🗑 Apagar", DadoDeBotao.Escrever(DadoDeBotao.ConfirmarApagar, lista.Id)),
                new Botao("Cancelar", DadoDeBotao.Escrever(DadoDeBotao.CancelarApagar)),
            ]]);
    }

    private async Task<Resposta> ApagarAsync(int listaId, CancellationToken ct)
    {
        var lista = db.Listas.Where(l => l.Id == listaId);
        var nome = await lista.Select(l => l.Nome).SingleOrDefaultAsync(ct);
        if (nome is null)
            return ListaApagada;

        // Os Itens vão junto pela chave estrangeira com remoção em cascata.
        await lista.ExecuteDeleteAsync(ct);
        return new Resposta($"🗑 Lista {nome} apagada.", EditarAnterior: true, Menu: await MenuAsync(ct));
    }

    /// <summary>`/listas`: todas as Listas de Compras com a contagem de pendentes e um botão para abrir cada uma.</summary>
    private async Task<Resposta> ListarAsync(CancellationToken ct)
    {
        var listas = await db.Listas
            .OrderBy(l => l.Nome)
            .Select(l => new { l.Id, l.Nome, Pendentes = l.Itens.Count(i => i.Estado == EstadoItem.Pendente) })
            .ToListAsync(ct);

        if (listas.Count == 0)
            return new Resposta("Você ainda não tem listas. Para criar uma: /papelaria cola, caderno e lápis");

        var botoes = listas
            .Select(l => (IReadOnlyList<Botao>)
                [new Botao($"🛒 {l.Nome} · {l.Pendentes}", DadoDeBotao.Escrever(DadoDeBotao.Abrir, l.Id))])
            .ToList();
        return new Resposta($"Suas listas ({listas.Count}), com os itens pendentes de cada uma:", botoes);
    }

    /// <summary>A Lista de Compras com um botão ✅ e um 🗑 por Item pendente, para editar a mensagem tocada.</summary>
    private async Task<Resposta> RedesenharAsync(int listaId, CancellationToken ct)
    {
        var lista = await ListasComPendentes().SingleOrDefaultAsync(l => l.Id == listaId, ct);

        return lista is null
            ? ListaApagada
            : Mostrar(lista) with { EditarAnterior = true };
    }

    private IQueryable<ListaDeCompras> ListasComPendentes() =>
        db.Listas.AsNoTracking()
            .Include(l => l.Itens.Where(i => i.Estado == EstadoItem.Pendente).OrderBy(i => i.Id));

    private static Resposta Mostrar(ListaDeCompras lista)
    {
        if (lista.Itens.Count == 0)
            return new Resposta($"🛒 {lista.Nome}\nNada pendente 🎉", Botoes: []);

        var botoes = lista.Itens
            .Select(i => (IReadOnlyList<Botao>)
            [
                new Botao($"✅ {i.Texto}", DadoDeBotao.Escrever(DadoDeBotao.Comprar, lista.Id, i.Id)),
                new Botao("🗑", DadoDeBotao.Escrever(DadoDeBotao.Remover, lista.Id, i.Id)),
            ])
            .ToList();
        return new Resposta($"🛒 {lista.Nome} · {lista.Itens.Count} pendente(s)\nToque num item quando comprar.", botoes);
    }

    private async Task<Resposta?> TratarTextoAsync(MensagemDeTexto mensagem, CancellationToken ct)
    {
        var aguardandoNome = pendentes.Ver(mensagem.ChatId) is { AguardandoNome: true } pendente ? pendente : null;

        if (Comando.Ler(mensagem.Texto) is not { } comando)
        {
            return aguardandoNome is not null
                ? await CriarListaPendenteAsync(mensagem, aguardandoNome, ct)
                : await PerguntarListaAsync(mensagem.ChatId, TextoDeItens.Dividir(mensagem.Texto), ct);
        }

        // Um comando no meio da espera pelo nome desiste da lista nova.
        if (aguardandoNome is not null)
            pendentes.Descartar(mensagem.ChatId);

        switch (comando.Nome)
        {
            case "start" or "help":
                return new Resposta(Ajuda);
            case "listas":
                return await ListarAsync(ct);
            case "apagar":
                return await PedirParaApagarAsync(comando.Argumentos, ct);
        }

        if (NomeDaLista.Tentar(comando.Nome) is not { } nome)
            return new Resposta($"\"{comando.Nome}\" não serve como nome de lista. {NomeDaLista.Regras}");

        var itens = TextoDeItens.Dividir(comando.Argumentos);
        return itens.Count == 0
            ? await MostrarAsync(nome, ct)
            : await AdicionarAsync(nome, itens, ct);
    }

    /// <summary>
    /// Itens sem Lista de Compras (texto sem comando, e depois a Mensagem de Voz): guarda e pergunta em qual
    /// lista adicionar, com um botão por lista existente e um para criar uma nova.
    /// </summary>
    public async Task<Resposta> PerguntarListaAsync(long chatId, IReadOnlyList<string> itens, CancellationToken ct)
    {
        if (itens.Count == 0)
            return new Resposta("Mande os itens separados por vírgula, ou veja /help.");

        return await PerguntarListaAsync(pendentes.Guardar(chatId, itens), ct);
    }

    private async Task<Resposta> PerguntarListaAsync(ItensPendentes.Pendente pendente, CancellationToken ct)
    {
        var listas = await db.Listas.OrderBy(l => l.Nome).Select(l => new { l.Id, l.Nome }).ToListAsync(ct);
        List<IReadOnlyList<Botao>> botoes =
        [
            .. listas.Select(l => (IReadOnlyList<Botao>)
                [new Botao($"🛒 {l.Nome}", DadoDeBotao.Escrever(DadoDeBotao.Escolher, l.Id, pendente.Numero))]),
            [new Botao("➕ Nova lista", DadoDeBotao.Escrever(DadoDeBotao.NovaLista, pendente.Numero))],
        ];
        return new Resposta($"Em qual lista adicionar {string.Join(", ", pendente.Itens)}?", botoes);
    }

    private async Task<Resposta> AdicionarPendentesAsync(long chatId, int listaId, int numero, CancellationToken ct)
    {
        if (pendentes.Ver(chatId) is not { } pendente || pendente.Numero != numero)
            return PerguntaVencida;

        var nome = await db.Listas.Where(l => l.Id == listaId).Select(l => l.Nome).SingleOrDefaultAsync(ct);
        if (nome is null)
        {
            // A lista sumiu depois da pergunta: pergunta de novo com as listas de agora.
            return await PerguntarListaAsync(pendente, ct) with { EditarAnterior = true };
        }

        pendentes.Descartar(chatId);

        // O nome veio do banco, então já segue as regras.
        return await AdicionarAsync(NomeDaLista.Tentar(nome)!, pendente.Itens, ct) with
        {
            Botoes = [], EditarAnterior = true,
        };
    }

    /// <summary>Depois de "Nova lista": o texto é o Nome da Lista; um nome inválido pede de novo.</summary>
    private async Task<Resposta> CriarListaPendenteAsync(MensagemDeTexto mensagem, ItensPendentes.Pendente pendente, CancellationToken ct)
    {
        if (NomeDaLista.Tentar(mensagem.Texto) is not { } nome)
            return new Resposta($"\"{mensagem.Texto.Trim()}\" não serve como nome de lista. {NomeDaLista.Regras} Tente outro nome.");

        pendentes.Descartar(mensagem.ChatId);
        return await AdicionarAsync(nome, pendente.Itens, ct);
    }

    /// <summary>`/nome` sem texto: mostra a lista, sem criá-la se ainda não existe.</summary>
    private async Task<Resposta> MostrarAsync(NomeDaLista nome, CancellationToken ct)
    {
        var lista = await ListasComPendentes().SingleOrDefaultAsync(l => l.Nome == nome.Valor, ct);

        return lista is null
            ? new Resposta($"🛒 {nome}\nA lista está vazia. Para adicionar: /{nome} cola, caderno e lápis")
            : Mostrar(lista);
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
        return new Resposta(string.Join('\n', linhas), Menu: nova ? await MenuAsync(ct) : null);
    }
}

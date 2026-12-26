using MarvimCompras.Core;

namespace MarvimCompras.Tests;

public class ListasEApagarTests(BancoDeTeste banco) : Conversa(banco)
{
    [Fact]
    public async Task Sem_listas_o_bot_ensina_a_criar_uma() =>
        Assert.StartsWith("Você ainda não tem listas.", (await Mandar("/listas")).Texto);

    [Fact]
    public async Task Listas_mostra_todas_em_ordem_com_os_pendentes()
    {
        await Mandar("/papelaria cola, caderno");
        await Mandar("/mercado leite");
        await Tocar(await Mandar("/papelaria"), "✅ cola");

        var resposta = await Mandar("/listas");

        Assert.Equal(["🛒 mercado · 1", "🛒 papelaria · 1"], Botoes(resposta).Select(b => b.Texto));
    }

    [Fact]
    public async Task Tocar_numa_lista_a_abre_numa_mensagem_nova()
    {
        await Mandar("/mercado leite, pão");

        var resposta = await Tocar(await Mandar("/listas"), "🛒 mercado · 2");

        Assert.Equal(["leite", "pão"], ItensMostrados(resposta));
        Assert.False(resposta.EditarAnterior);
    }

    [Fact]
    public async Task Apagar_so_remove_depois_da_confirmacao()
    {
        await Mandar("/papelaria cola, caderno");
        await Mandar("/mercado leite");

        var pergunta = await Mandar("/apagar papelaria");
        Assert.StartsWith("Apagar a lista papelaria e os 2 item(ns)", pergunta.Texto);
        Assert.Equal(["mercado", "papelaria"], await ListasNoBanco());

        var resposta = await Tocar(pergunta, "🗑 Apagar");

        Assert.Equal("🗑 Lista papelaria apagada.", resposta.Texto);
        Assert.Equal(["mercado"], await ListasNoBanco());
        Assert.Equal(["leite"], (await ItensNoBanco()).Select(i => i.Texto));
        Assert.DoesNotContain(resposta.Menu!, c => c.Comando == "papelaria");
    }

    [Fact]
    public async Task Cancelar_nao_apaga_nada()
    {
        await Mandar("/papelaria cola");

        var resposta = await Tocar(await Mandar("/apagar papelaria"), "Cancelar");

        Assert.Equal("Nada foi apagado.", resposta.Texto);
        Assert.Equal(["papelaria"], await ListasNoBanco());
    }

    [Fact]
    public async Task Confirmar_duas_vezes_avisa_que_a_lista_ja_nao_existe()
    {
        await Mandar("/papelaria cola");
        var pergunta = await Mandar("/apagar papelaria");
        await Tocar(pergunta, "🗑 Apagar");

        Assert.Equal("Essa lista não existe mais.", (await Tocar(pergunta, "🗑 Apagar")).Texto);
    }

    [Theory]
    [InlineData("/apagar", "Diga qual lista apagar: /apagar papelaria")]
    [InlineData("/apagar padaria", "A lista \"padaria\" não existe. Veja /listas.")]
    [InlineData("/apagar nome inválido", "A lista \"nome inválido\" não existe. Veja /listas.")]
    public async Task Apagar_sem_uma_lista_que_existe_explica_o_erro(string mensagem, string esperado) =>
        Assert.Equal(esperado, (await Mandar(mensagem)).Texto);

    [Fact]
    public async Task O_menu_traz_os_comandos_fixos_e_depois_as_listas_em_ordem()
    {
        await Mandar("/papelaria cola");

        var resposta = await Mandar("/mercado leite");

        string[] esperado = ["listas", "apagar", "help", "mercado", "papelaria"];
        Assert.Equal(esperado, resposta.Menu!.Select(c => c.Comando));
        Assert.Equal(esperado, (await Menu()).Select(c => c.Comando));
    }

    [Fact]
    public async Task O_menu_para_nos_100_comandos_que_o_Telegram_aceita()
    {
        await using (var db = Banco.NovoContexto())
        {
            db.Listas.AddRange(Enumerable.Range(1, 120).Select(n =>
                new Data.ListaDeCompras { Nome = $"lista{n}", CriadaEm = DateTimeOffset.UtcNow }));
            await db.SaveChangesAsync();
        }

        Assert.Equal(100, (await Menu()).Count);
    }

    [Theory]
    [InlineData("/start")]
    [InlineData("/help")]
    public async Task Start_e_help_explicam_o_bot(string mensagem) =>
        Assert.Equal(BotDeCompras.Ajuda, (await Mandar(mensagem)).Texto);

    [Fact]
    public async Task Mensagem_que_nao_e_texto_recebe_um_aviso() =>
        Assert.Equal(BotDeCompras.NaoSuportada, (await Tratar(new MensagemNaoSuportada(Chat)))!.Texto);
}

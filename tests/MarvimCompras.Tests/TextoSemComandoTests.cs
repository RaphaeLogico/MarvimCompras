namespace MarvimCompras.Tests;

public class TextoSemComandoTests(BancoDeTeste banco) : Conversa(banco)
{
    private const string PerguntaVencida = "Essa pergunta não vale mais";

    [Fact]
    public async Task O_bot_pergunta_a_lista_e_adiciona_na_escolhida()
    {
        await Mandar("/papelaria cola");
        await Mandar("/mercado leite");

        var pergunta = await Mandar("pão, café");
        Assert.Equal("Em qual lista adicionar pão, café?", pergunta.Texto);
        Assert.Equal(["🛒 mercado", "🛒 papelaria", "➕ Nova lista"], Botoes(pergunta).Select(b => b.Texto));

        var resposta = await Tocar(pergunta, "🛒 mercado");

        Assert.Equal("🛒 mercado\n✅ Adicionados: pão, café", resposta.Texto);
        Assert.True(resposta.EditarAnterior);
        Assert.Empty(resposta.Botoes!);
        Assert.Equal(["leite", "pão", "café"], ItensMostrados(await Mandar("/mercado")));
    }

    [Fact]
    public async Task Nova_lista_pede_o_nome_e_adiciona_nela()
    {
        var pedido = await Tocar(await Mandar("pão"), "➕ Nova lista");
        Assert.StartsWith("Qual o nome da nova lista para pão?", pedido.Texto);

        var resposta = await Mandar("Padaria");

        Assert.Equal("🛒 Lista nova: padaria\n✅ Adicionados: pão", resposta.Texto);
        Assert.Contains(resposta.Menu!, c => c.Comando == "padaria");
    }

    [Fact]
    public async Task Nome_invalido_pede_outro_sem_perder_os_itens()
    {
        await Tocar(await Mandar("pão"), "➕ Nova lista");

        var recusa = await Mandar("minha padaria");
        Assert.EndsWith("Tente outro nome.", recusa.Texto);

        Assert.Equal("🛒 Lista nova: padaria\n✅ Adicionados: pão", (await Mandar("padaria")).Texto);
    }

    [Fact]
    public async Task Um_comando_desiste_da_lista_nova()
    {
        await Tocar(await Mandar("pão"), "➕ Nova lista");
        await Mandar("/listas");

        Assert.Equal("Em qual lista adicionar padaria?", (await Mandar("padaria")).Texto);
    }

    [Fact]
    public async Task Pergunta_antiga_nao_pega_os_itens_mais_novos()
    {
        await Mandar("/mercado leite");
        var antiga = await Mandar("pão");
        var nova = await Mandar("café");

        Assert.StartsWith(PerguntaVencida, (await Tocar(antiga, "🛒 mercado")).Texto);
        Assert.StartsWith(PerguntaVencida, (await Tocar(antiga, "➕ Nova lista")).Texto);
        Assert.Equal("🛒 mercado\n✅ Adicionados: café", (await Tocar(nova, "🛒 mercado")).Texto);
    }

    [Fact]
    public async Task Pergunta_ja_respondida_ou_de_antes_de_um_reinicio_nao_vale()
    {
        await Mandar("/mercado leite");
        var respondida = await Mandar("pão");
        await Tocar(respondida, "🛒 mercado");
        Assert.StartsWith(PerguntaVencida, (await Tocar(respondida, "🛒 mercado")).Texto);

        var pergunta = await Mandar("café");
        ReiniciarBot();

        Assert.StartsWith(PerguntaVencida, (await Tocar(pergunta, "🛒 mercado")).Texto);
        Assert.Equal(["leite", "pão"], ItensMostrados(await Mandar("/mercado")));
    }

    [Fact]
    public async Task Se_a_lista_escolhida_foi_apagada_o_bot_pergunta_de_novo()
    {
        await Mandar("/mercado leite");
        await Mandar("/papelaria cola");
        var pergunta = await Mandar("pão");
        await Tocar(await Mandar("/apagar mercado"), "🗑 Apagar");

        var resposta = await Tocar(pergunta, "🛒 mercado");

        Assert.Equal("Em qual lista adicionar pão?", resposta.Texto);
        Assert.True(resposta.EditarAnterior);
        Assert.Equal(["🛒 papelaria", "➕ Nova lista"], Botoes(resposta).Select(b => b.Texto));
    }

    [Fact]
    public async Task Cada_chat_tem_a_sua_pergunta()
    {
        await Mandar("/mercado leite");
        var pergunta = await Mandar("pão");
        await Mandar("café", chat: 99);

        Assert.Equal("🛒 mercado\n✅ Adicionados: pão", (await Tocar(pergunta, "🛒 mercado")).Texto);
    }

    [Theory]
    [InlineData(",")]
    [InlineData("  ")]
    public async Task Texto_sem_nenhum_item_ensina_a_usar(string texto) =>
        Assert.StartsWith("Mande os itens separados por vírgula", (await Mandar(texto)).Texto);
}

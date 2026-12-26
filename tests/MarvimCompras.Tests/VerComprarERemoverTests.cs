using MarvimCompras.Data;

namespace MarvimCompras.Tests;

public class VerComprarERemoverTests(BancoDeTeste banco) : Conversa(banco)
{
    [Fact]
    public async Task Consultar_uma_lista_que_nao_existe_nao_a_cria()
    {
        var resposta = await Mandar("/papelaria");

        Assert.StartsWith("🛒 papelaria\nA lista está vazia.", resposta.Texto);
        Assert.Empty(await ListasNoBanco());
    }

    [Fact]
    public async Task Comprar_tira_o_item_da_mensagem_e_grava_a_compra()
    {
        await Mandar("/papelaria cola, caderno");

        var resposta = await Tocar(await Mandar("/papelaria"), "✅ cola");

        Assert.True(resposta.EditarAnterior);
        Assert.Equal(["caderno"], ItensMostrados(resposta));
        var cola = (await ItensNoBanco()).Single(i => i.Texto == "cola");
        Assert.Equal(EstadoItem.Comprado, cola.Estado);
        Assert.NotNull(cola.CompradoEm);
    }

    [Fact]
    public async Task Remover_apaga_so_o_item_tocado()
    {
        await Mandar("/papelaria cola, caderno");

        var resposta = await Remover(await Mandar("/papelaria"), "cola");

        Assert.True(resposta.EditarAnterior);
        Assert.Equal(["caderno"], ItensMostrados(resposta));
        Assert.Equal(["caderno"], (await ItensNoBanco()).Select(i => i.Texto));
    }

    [Fact]
    public async Task Comprar_o_ultimo_item_mantem_a_lista_e_tira_os_botoes()
    {
        await Mandar("/papelaria cola");

        var resposta = await Tocar(await Mandar("/papelaria"), "✅ cola");

        Assert.Equal("🛒 papelaria\nNada pendente 🎉", resposta.Texto);
        Assert.NotNull(resposta.Botoes);
        Assert.Empty(resposta.Botoes);
        Assert.Equal(["papelaria"], await ListasNoBanco());
    }

    [Fact]
    public async Task Botao_antigo_so_redesenha_a_lista()
    {
        await Mandar("/papelaria cola, caderno");
        var antiga = await Mandar("/papelaria");
        await Tocar(antiga, "✅ cola");
        var compradoEm = (await ItensNoBanco()).Single(i => i.Texto == "cola").CompradoEm;

        var compraDeNovo = await Tocar(antiga, "✅ cola");
        var remocao = await Remover(antiga, "cola");

        Assert.Equal(["caderno"], ItensMostrados(compraDeNovo));
        Assert.Equal(["caderno"], ItensMostrados(remocao));
        Assert.Equal(compradoEm, (await ItensNoBanco()).Single(i => i.Texto == "cola").CompradoEm);
    }

    [Fact]
    public async Task Botao_com_o_item_de_outra_lista_nao_muda_nada()
    {
        await Mandar("/papelaria cola");
        await Mandar("/mercado leite");
        var itens = await ItensNoBanco();
        var (cola, leite) = (itens[0], itens[1]);

        await TocarDado($"buy:{cola.ListaId}:{leite.Id}");
        await TocarDado($"del:{cola.ListaId}:{leite.Id}");

        Assert.All(await ItensNoBanco(), i => Assert.Equal(EstadoItem.Pendente, i.Estado));
        Assert.Equal(2, (await ItensNoBanco()).Count);
    }

    [Fact]
    public async Task Botao_de_uma_lista_apagada_avisa()
    {
        await Mandar("/papelaria cola");
        var antiga = await Mandar("/papelaria");
        await Tocar(await Mandar("/apagar papelaria"), "🗑 Apagar");

        var resposta = await Tocar(antiga, "✅ cola");

        Assert.Equal("Essa lista não existe mais.", resposta.Texto);
        Assert.True(resposta.EditarAnterior);
    }

    [Theory]
    [InlineData("")]
    [InlineData("xyz:1")]
    [InlineData("buy:1")]
    [InlineData("buy:um:dois")]
    public async Task Botao_com_dado_desconhecido_e_ignorado(string dado) => Assert.Null(await TocarDado(dado));
}

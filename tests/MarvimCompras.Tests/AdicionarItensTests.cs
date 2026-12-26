using MarvimCompras.Data;

namespace MarvimCompras.Tests;

public class AdicionarItensTests(BancoDeTeste banco) : Conversa(banco)
{
    [Fact]
    public async Task O_comando_cria_a_lista_e_adiciona_cada_item()
    {
        var resposta = await Mandar("/papelaria cola, caderno e lápis");

        Assert.Equal("🛒 Lista nova: papelaria\n✅ Adicionados: cola, caderno, lápis", resposta.Texto);
        Assert.Equal(["cola", "caderno", "lápis"], ItensMostrados(await Mandar("/papelaria")));
    }

    [Fact]
    public async Task Adicionar_a_uma_lista_que_existe_nao_cria_outra()
    {
        await Mandar("/papelaria cola");

        var resposta = await Mandar("/Papelaria@MarvimComprasBot caderno");

        Assert.Equal("🛒 papelaria\n✅ Adicionados: caderno", resposta.Texto);
        Assert.Null(resposta.Menu);
        Assert.Equal(["papelaria"], await ListasNoBanco());
    }

    [Fact]
    public async Task Item_ja_pendente_e_ignorado_sem_olhar_maiusculas_nem_espacos()
    {
        await Mandar("/papelaria Papel  sulfite");

        var resposta = await Mandar("/papelaria papel sulfite, cola");

        Assert.Equal("🛒 papelaria\n✅ Adicionados: cola\n↩️ Já estavam na lista: papel sulfite", resposta.Texto);
        Assert.Equal(["Papel  sulfite", "cola"], ItensMostrados(await Mandar("/papelaria")));
    }

    [Fact]
    public async Task O_mesmo_item_pode_estar_em_duas_listas()
    {
        await Mandar("/papelaria cola");

        var resposta = await Mandar("/mercado cola");

        Assert.Equal("🛒 Lista nova: mercado\n✅ Adicionados: cola", resposta.Texto);
    }

    [Fact]
    public async Task Item_comprado_pode_voltar_para_a_lista()
    {
        await Mandar("/mercado leite");
        await Tocar(await Mandar("/mercado"), "✅ leite");

        await Mandar("/mercado leite");

        Assert.Equal(["leite"], ItensMostrados(await Mandar("/mercado")));
        Assert.Equal([EstadoItem.Comprado, EstadoItem.Pendente], (await ItensNoBanco()).Select(i => i.Estado));
    }

    [Theory]
    [InlineData("/papelária cola", "papelária")]
    [InlineData("/2mercado cola", "2mercado")]
    public async Task Nome_invalido_e_recusado_com_as_regras(string mensagem, string nome)
    {
        var resposta = await Mandar(mensagem);

        Assert.StartsWith($"\"{nome}\" não serve como nome de lista.", resposta.Texto);
        Assert.Empty(await ListasNoBanco());
    }
}

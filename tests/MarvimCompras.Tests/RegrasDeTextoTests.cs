using MarvimCompras.Core;

namespace MarvimCompras.Tests;

/// <summary>As regras que não precisam de banco: comandos, nomes, Itens e dados dos botões.</summary>
public class RegrasDeTextoTests
{
    [Theory]
    [InlineData("/papelaria", "papelaria", "")]
    [InlineData("  /Papelaria  cola, lápis ", "papelaria", "cola, lápis")]
    [InlineData("/papelaria@MeuBot cola", "papelaria", "cola")]
    [InlineData("/papelaria\ncola\nlápis", "papelaria", "cola\nlápis")]
    public void Le_um_comando(string texto, string nome, string argumentos) =>
        Assert.Equal(new Comando(nome, argumentos), Comando.Ler(texto));

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("leite")]
    [InlineData("leite /mercado")]
    public void O_que_nao_comeca_com_barra_nao_e_comando(string texto) => Assert.Null(Comando.Ler(texto));

    [Theory]
    [InlineData("cola, caderno e lápis", "cola|caderno|lápis")]
    [InlineData("cola\r\ncaderno\nlápis", "cola|caderno|lápis")]
    [InlineData("pão E leite", "pão|leite")]
    [InlineData("2 cadernos,, , cola,", "2 cadernos|cola")]
    [InlineData("Cola, cola , COLA", "Cola")]
    [InlineData("café, cafe", "café|cafe")]
    [InlineData("leite, erva-doce, pepino", "leite|erva-doce|pepino")]
    [InlineData(" , ", "")]
    public void Divide_o_texto_em_itens(string texto, string esperado) =>
        Assert.Equal(esperado, string.Join('|', TextoDeItens.Dividir(texto)));

    [Theory]
    [InlineData("papelaria", "papelaria")]
    [InlineData(" Loja_2 ", "loja_2")]
    [InlineData("a", "a")]
    [InlineData("abcdefghijklmnopqrstuvwxyz012345", "abcdefghijklmnopqrstuvwxyz012345")]
    public void Aceita_um_nome_de_lista_valido(string texto, string valor) =>
        Assert.Equal(valor, NomeDaLista.Tentar(texto)?.Valor);

    [Theory]
    [InlineData("")]
    [InlineData("papelária")]
    [InlineData("minha lista")]
    [InlineData("casa-nova")]
    [InlineData("_casa")]
    [InlineData("123")]
    [InlineData("abcdefghijklmnopqrstuvwxyz0123456")]
    [InlineData("start")]
    [InlineData("help")]
    [InlineData("listas")]
    [InlineData("Apagar")]
    public void Recusa_um_nome_de_lista_invalido_ou_reservado(string texto) => Assert.Null(NomeDaLista.Tentar(texto));

    [Fact]
    public void O_dado_do_botao_vai_e_volta()
    {
        var dado = DadoDeBotao.Ler(DadoDeBotao.Escrever(DadoDeBotao.Comprar, 12, 345))!;

        Assert.Equal(DadoDeBotao.Comprar, dado.Acao);
        Assert.Equal([12, 345], dado.Ids);
    }

    [Fact]
    public void O_maior_dado_de_botao_cabe_no_limite_do_Telegram() =>
        Assert.True(DadoDeBotao.Escrever(DadoDeBotao.Escolher, int.MaxValue, int.MaxValue).Length <= 64);

    [Theory]
    [InlineData("buy:um")]
    [InlineData("buy:")]
    [InlineData("buy:99999999999")]
    public void Dado_de_botao_com_id_invalido_nao_e_lido(string dado) => Assert.Null(DadoDeBotao.Ler(dado));
}

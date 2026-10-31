namespace MarvimCompras.Core;

/// <summary>
/// O núcleo do bot: recebe uma mensagem de entrada e devolve a resposta. Não conhece o Telegram,
/// então qualquer canal (inclusive a futura transcrição de áudio) entra por aqui.
/// </summary>
public class BotDeCompras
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

    public Task<Resposta?> TratarAsync(MensagemDeEntrada mensagem, CancellationToken ct = default) =>
        mensagem switch
        {
            MensagemNaoSuportada => Task.FromResult<Resposta?>(new Resposta(NaoSuportada)),
            MensagemDeTexto texto => Task.FromResult(TratarTexto(texto)),
            _ => Task.FromResult<Resposta?>(null),
        };

    private static Resposta? TratarTexto(MensagemDeTexto mensagem)
    {
        var comando = Comando.Ler(mensagem.Texto);
        return comando?.Nome switch
        {
            "start" or "help" => new Resposta(Ajuda),
            _ => new Resposta("Ainda não sei fazer isso. Veja /help."),
        };
    }
}

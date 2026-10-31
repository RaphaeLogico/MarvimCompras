namespace MarvimCompras.Core;

/// <summary>O que chega ao Bot de Compras, já sem nada do Telegram.</summary>
public abstract record MensagemDeEntrada(long ChatId);

/// <summary>Uma mensagem de texto, com ou sem comando.</summary>
public sealed record MensagemDeTexto(long ChatId, string Texto) : MensagemDeEntrada(ChatId);

/// <summary>O toque num botão de uma mensagem do bot.</summary>
public sealed record ToqueEmBotao(long ChatId, string Dado) : MensagemDeEntrada(ChatId);

/// <summary>Foto, áudio, figurinha ou qualquer outra coisa que não é texto.</summary>
public sealed record MensagemNaoSuportada(long ChatId) : MensagemDeEntrada(ChatId);

public sealed record Botao(string Texto, string Dado);

public sealed record ComandoDoMenu(string Comando, string Descricao);

/// <summary>O que o Bot de Compras devolve para o adaptador enviar.</summary>
/// <param name="Botoes">Linhas de botões abaixo do texto.</param>
/// <param name="EditarAnterior">Editar a mensagem do botão tocado em vez de mandar uma nova.</param>
/// <param name="Menu">A nova lista de comandos do menu, quando ela mudou.</param>
public sealed record Resposta(
    string Texto,
    IReadOnlyList<IReadOnlyList<Botao>>? Botoes = null,
    bool EditarAnterior = false,
    IReadOnlyList<ComandoDoMenu>? Menu = null);

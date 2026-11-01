using MarvimCompras.Core;
using Microsoft.Extensions.Options;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace MarvimCompras.Bot;

/// <summary>
/// Liga o Telegram ao Bot de Compras: converte updates em mensagens de entrada e respostas em chamadas à API.
/// Nenhuma regra de negócio mora aqui.
/// </summary>
public class AdaptadorTelegram(
    ITelegramBotClient telegram,
    IServiceScopeFactory scopes,
    IOptions<TelegramOptions> options,
    ILogger<AdaptadorTelegram> logger) : BackgroundService, IUpdateHandler
{
    private readonly long _chatAutorizado = options.Value.ChatId;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var perfil = await telegram.GetMe(ct);
        logger.LogInformation("Bot @{Usuario} ouvindo o chat {ChatId}", perfil.Username, _chatAutorizado);

        // O menu pode ter ficado para trás (listas mudadas com o bot parado, ou antes deste recurso existir).
        // Um menu desatualizado não justifica derrubar o bot.
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var menu = await scope.ServiceProvider.GetRequiredService<BotDeCompras>().MenuAsync(ct);
            await AtualizarMenu(menu, ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogWarning(e, "Não consegui sincronizar o menu de comandos na inicialização");
        }

        await telegram.ReceiveAsync(this, new ReceiverOptions
        {
            AllowedUpdates = [UpdateType.Message, UpdateType.CallbackQuery],
            DropPendingUpdates = false,
        }, ct);
    }

    public async Task HandleUpdateAsync(ITelegramBotClient bot, Update update, CancellationToken ct)
    {
        var (entrada, mensagemTocada, callbackId) = Converter(update);
        if (entrada is null || entrada.ChatId != _chatAutorizado)
            return;

        // Responder logo: sem isso o botão fica "carregando", e o Telegram só espera alguns segundos.
        if (callbackId is not null)
            await bot.AnswerCallbackQuery(callbackId, cancellationToken: ct);

        await using var scope = scopes.CreateAsyncScope();
        var resposta = await scope.ServiceProvider.GetRequiredService<BotDeCompras>().TratarAsync(entrada, ct);
        if (resposta is not null)
            await Enviar(entrada.ChatId, resposta, mensagemTocada, ct);
    }

    public async Task HandleErrorAsync(ITelegramBotClient bot, Exception exception, HandleErrorSource source, CancellationToken ct)
    {
        logger.LogError(exception, "Erro do Telegram ({Origem})", source);
        // O receiver tenta de novo na hora; sem pausa, uma rede fora do ar ou um token errado inunda o log.
        if (source == HandleErrorSource.PollingError)
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
    }

    private static (MensagemDeEntrada? Entrada, int? MensagemTocada, string? CallbackId) Converter(Update update)
    {
        if (update.CallbackQuery is { Message: { } tocada, Data: { } dado } callback)
            return (new ToqueEmBotao(tocada.Chat.Id, dado), tocada.MessageId, callback.Id);

        if (update.Message is { } mensagem)
        {
            MensagemDeEntrada entrada = mensagem.Text is { } texto
                ? new MensagemDeTexto(mensagem.Chat.Id, texto)
                : new MensagemNaoSuportada(mensagem.Chat.Id);
            return (entrada, null, null);
        }

        return (null, null, null);
    }

    private async Task Enviar(long chatId, Resposta resposta, int? mensagemTocada, CancellationToken ct)
    {
        var teclado = resposta.Botoes is null
            ? null
            : new InlineKeyboardMarkup(resposta.Botoes.Select(linha =>
                linha.Select(b => InlineKeyboardButton.WithCallbackData(b.Texto, b.Dado))));

        if (resposta.EditarAnterior && mensagemTocada is { } id)
        {
            try
            {
                await telegram.EditMessageText(chatId, id, resposta.Texto, replyMarkup: teclado, cancellationToken: ct);
            }
            catch (ApiRequestException e) when (e.Message.Contains("message is not modified"))
            {
                // Toque num botão antigo que não mudou nada: a mensagem já mostra o estado atual.
            }
        }
        else
            await telegram.SendMessage(chatId, resposta.Texto, replyMarkup: teclado, cancellationToken: ct);

        if (resposta.Menu is not null)
            await AtualizarMenu(resposta.Menu, ct);
    }

    private Task AtualizarMenu(IReadOnlyList<ComandoDoMenu> menu, CancellationToken ct) =>
        telegram.SetMyCommands(menu.Select(c => new BotCommand(c.Comando, c.Descricao)), cancellationToken: ct);
}

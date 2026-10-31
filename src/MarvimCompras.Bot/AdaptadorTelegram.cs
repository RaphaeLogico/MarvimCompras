using MarvimCompras.Core;
using MarvimCompras.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Telegram.Bot;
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
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ComprasDbContext>();
            await db.Database.MigrateAsync(ct);
        }

        var eu = await telegram.GetMe(ct);
        logger.LogInformation("Bot @{Usuario} ouvindo o chat {ChatId}", eu.Username, _chatAutorizado);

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

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var resposta = await scope.ServiceProvider.GetRequiredService<BotDeCompras>().TratarAsync(entrada, ct);
            if (resposta is not null)
                await Enviar(entrada.ChatId, resposta, mensagemTocada, ct);
        }
        finally
        {
            // Sem isso o botão fica "carregando" no Telegram.
            if (callbackId is not null)
                await bot.AnswerCallbackQuery(callbackId, cancellationToken: ct);
        }
    }

    public Task HandleErrorAsync(ITelegramBotClient bot, Exception exception, HandleErrorSource source, CancellationToken ct)
    {
        logger.LogError(exception, "Erro do Telegram ({Origem})", source);
        return Task.CompletedTask;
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
            await telegram.EditMessageText(chatId, id, resposta.Texto, replyMarkup: teclado, cancellationToken: ct);
        else
            await telegram.SendMessage(chatId, resposta.Texto, replyMarkup: teclado, cancellationToken: ct);

        if (resposta.Menu is not null)
            await telegram.SetMyCommands(resposta.Menu.Select(c => new BotCommand(c.Comando, c.Descricao)), cancellationToken: ct);
    }
}

using MarvimCompras.Bot;
using MarvimCompras.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.ReplyMarkups;

namespace MarvimCompras.Tests;

/// <summary>O caminho inteiro, do update do Telegram às chamadas de volta, com o banco de verdade.</summary>
[Collection(ColecaoComBanco.Nome)]
public sealed class AdaptadorTelegramTests : IAsyncLifetime
{
    private const long ChatAutorizado = 42;

    private readonly BancoDeTeste _banco;
    private readonly ServiceProvider _servicos;
    private readonly ITelegramBotClient _cliente;
    private readonly TelegramFalso _telegram;
    private readonly AdaptadorTelegram _adaptador;

    public AdaptadorTelegramTests(BancoDeTeste banco)
    {
        _banco = banco;
        _servicos = new ServiceCollection()
            .AddScoped(_ => banco.NovoContexto())
            .AddSingleton<ItensPendentes>()
            .AddScoped<BotDeCompras>()
            .BuildServiceProvider();
        (_cliente, _telegram) = TelegramFalso.Criar();
        _adaptador = new AdaptadorTelegram(
            _cliente,
            _servicos.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new TelegramOptions { Token = "token", ChatId = ChatAutorizado }),
            NullLogger<AdaptadorTelegram>.Instance);
    }

    public Task InitializeAsync() => _banco.EsvaziarAsync();

    public async Task DisposeAsync()
    {
        _adaptador.Dispose();
        await _servicos.DisposeAsync();
    }

    [Fact]
    public async Task Lista_nova_envia_a_resposta_e_atualiza_o_menu()
    {
        await Receber(Texto("/papelaria cola"));

        Assert.Collection(_telegram.Requisicoes,
            r =>
            {
                var envio = Assert.IsType<SendMessageRequest>(r);
                Assert.Equal(ChatAutorizado, envio.ChatId.Identifier);
                Assert.Equal("🛒 Lista nova: papelaria\n✅ Adicionados: cola", envio.Text);
            },
            r => Assert.Contains(Assert.IsType<SetMyCommandsRequest>(r).Commands, c => c.Command == "papelaria"));
    }

    [Fact]
    public async Task Outro_chat_e_ignorado_em_silencio()
    {
        await Receber(Texto("/papelaria cola", chat: 666));
        await Receber(Toque("rmok:1", chat: 666));

        Assert.Empty(_telegram.Requisicoes);
        await using var db = _banco.NovoContexto();
        Assert.Empty(db.Listas);
    }

    [Fact]
    public async Task Toque_responde_ao_botao_antes_de_editar_a_mensagem_tocada()
    {
        await Receber(Texto("/papelaria cola, caderno"));
        await Receber(Texto("/papelaria"));
        var teclado = Assert.IsType<InlineKeyboardMarkup>(
            _telegram.Requisicoes.OfType<SendMessageRequest>().Last().ReplyMarkup);
        var antes = _telegram.Requisicoes.Count;

        await Receber(Toque(teclado.InlineKeyboard.First().First().CallbackData!, mensagem: 7));

        Assert.Collection(_telegram.Requisicoes.Skip(antes),
            r => Assert.Equal("callback", Assert.IsType<AnswerCallbackQueryRequest>(r).CallbackQueryId),
            r =>
            {
                var edicao = Assert.IsType<EditMessageTextRequest>(r);
                Assert.Equal(7, edicao.MessageId);
                Assert.StartsWith("🛒 papelaria · 1 pendente(s)", edicao.Text);
            });
    }

    [Fact]
    public async Task Edicao_que_nao_muda_nada_nao_e_erro()
    {
        _telegram.Falha = r => r is EditMessageTextRequest
            ? new ApiRequestException("Bad Request: message is not modified", 400)
            : null;

        await Receber(Toque("rmno"));

        Assert.IsType<EditMessageTextRequest>(_telegram.Requisicoes[^1]);
    }

    [Fact]
    public async Task Outra_falha_do_Telegram_ao_editar_nao_e_escondida()
    {
        _telegram.Falha = r => r is EditMessageTextRequest ? new ApiRequestException("Forbidden", 403) : null;

        await Assert.ThrowsAsync<ApiRequestException>(() => Receber(Toque("rmno")));
    }

    [Fact]
    public async Task Foto_recebe_o_aviso_de_que_nao_e_suportada()
    {
        await Receber(new Update { Message = new Message { Chat = new Chat { Id = ChatAutorizado }, Photo = [] } });

        Assert.Equal(BotDeCompras.NaoSuportada, Assert.IsType<SendMessageRequest>(Assert.Single(_telegram.Requisicoes)).Text);
    }

    private Task Receber(Update update) => _adaptador.HandleUpdateAsync(_cliente, update, CancellationToken.None);

    private static Update Texto(string texto, long chat = ChatAutorizado) =>
        new() { Message = new Message { Chat = new Chat { Id = chat }, Text = texto } };

    private static Update Toque(string dado, long chat = ChatAutorizado, int mensagem = 1) =>
        new()
        {
            CallbackQuery = new CallbackQuery
            {
                Id = "callback",
                Data = dado,
                Message = new Message { Id = mensagem, Chat = new Chat { Id = chat } },
            },
        };
}

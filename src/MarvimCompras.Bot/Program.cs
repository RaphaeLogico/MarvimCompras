using MarvimCompras.Bot;
using MarvimCompras.Core;
using MarvimCompras.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Telegram.Bot;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<TelegramOptions>()
    .Bind(builder.Configuration.GetSection(TelegramOptions.Secao))
    .ValidateDataAnnotations()
    .Validate(o => o.ChatId != 0, "Falta o Telegram:ChatId (o chat atendido pelo bot).")
    .ValidateOnStart();

var connectionString = builder.Configuration.GetConnectionString("Compras")
    ?? throw new InvalidOperationException(
        "Falta a connection string 'Compras' (user-secrets ou a variável ConnectionStrings__Compras).");
builder.Services.AddDbContext<ComprasDbContext>(o => o.UseNpgsql(connectionString));

builder.Services.AddSingleton<ITelegramBotClient>(sp =>
    new TelegramBotClient(sp.GetRequiredService<IOptions<TelegramOptions>>().Value.Token));
builder.Services.AddSingleton<TextosPendentes>();
builder.Services.AddScoped<BotDeCompras>();
builder.Services.AddHostedService<AdaptadorTelegram>();

var host = builder.Build();

await using (var scope = host.Services.CreateAsyncScope())
    await scope.ServiceProvider.GetRequiredService<ComprasDbContext>().Database.MigrateAsync();

await host.RunAsync();

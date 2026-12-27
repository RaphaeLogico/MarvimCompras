# MarvimCompras

[![Tests](https://github.com/raphael-oliveira-io/MarvimCompras/actions/workflows/tests.yml/badge.svg)](https://github.com/raphael-oliveira-io/MarvimCompras/actions/workflows/tests.yml)

A Telegram bot for shopping lists, one per shop or subject, stored in PostgreSQL. A list needs no setup: its name is the command, so `/papelaria cola, caderno e lápis` creates the list "papelaria" (stationery shop) and adds three items to it.

Built with C#, .NET 10 and Entity Framework Core. The bot speaks Portuguese, and so do the code comments and domain terms. It grew out of [Marvim](https://github.com/raphael-oliveira-io/Marvim), my personal assistant for Telegram.

## What it does

| Message | Result |
|---|---|
| `/papelaria cola, caderno e lápis` | Adds the items, creating the list if needed. Items already pending are skipped. |
| `/papelaria` | Shows what is left to buy, with buttons to mark each item as bought or remove it |
| `/listas` | Shows every list with its number of pending items |
| `/apagar papelaria` | Deletes the list after a confirmation |
| `leite, pão` | Asks which list to add the items to, or creates a new one |

Telegram's command menu shows your lists and is updated whenever one is created or deleted.

## Architecture

| Project | Responsibility |
|---|---|
| `MarvimCompras.Core` | The bot's rules: takes an incoming message and returns a reply. It knows nothing about Telegram. |
| `MarvimCompras.Data` | EF Core model and migrations for PostgreSQL |
| `MarvimCompras.Bot` | Worker service that turns Telegram updates into messages and replies into API calls |

- **The core has no Telegram dependency.** `BotDeCompras` receives a plain message and returns a plain reply, so whole conversations can be tested without a network, and other inputs such as voice can use the same entry point.
- **The database enforces the rules too.** List names are unique, and a partial unique index blocks duplicates only among pending items, so something you already bought can go back on the list.
- **Old buttons are safe.** Telegram keeps old messages clickable. Tapping a button for an item that is gone just redraws the list, and an expired question never picks up items from a newer one.
- **Single user.** Messages from any other chat are ignored.

The choice of PostgreSQL is explained in [ADR 0001](docs/adr/0001-postgres-em-vez-do-vault.md), and the domain language is in [`GLOSSARY.md`](GLOSSARY.md). I use AI tools during development.

## Running it

You need the .NET 10 SDK, a PostgreSQL server, a bot token from [@BotFather](https://t.me/BotFather) and your Telegram chat id.

```bash
cd src/MarvimCompras.Bot
dotnet user-secrets set "Telegram:Token" "your-bot-token"
dotnet user-secrets set "Telegram:ChatId" "your-chat-id"
dotnet user-secrets set "ConnectionStrings:Compras" "Host=localhost;Database=marvim_compras;Username=your-user;Password=your-password"
dotnet run
```

Environment variables work too, such as `Telegram__Token`. Migrations are applied when the bot starts.

## Tests

```bash
dotnet test
```

The tests need Docker. [Testcontainers](https://dotnet.testcontainers.org/) starts a disposable PostgreSQL, so queries, migrations and constraints run against the real database. Most tests are conversations: send this message, expect that reply. The Telegram adapter is tested with a fake client, so no token is needed.

## License

[MIT](LICENSE)

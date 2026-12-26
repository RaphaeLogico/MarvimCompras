using MarvimCompras.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace MarvimCompras.Tests;

/// <summary>Um Postgres descartável em Docker, com as migrations do projeto, compartilhado pelos testes de integração.</summary>
public sealed class BancoDeTeste : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public ComprasDbContext NovoContexto() =>
        new(new DbContextOptionsBuilder<ComprasDbContext>().UseNpgsql(_postgres.GetConnectionString()).Options);

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var db = NovoContexto();
        await db.Database.MigrateAsync();
    }

    public async Task EsvaziarAsync()
    {
        await using var db = NovoContexto();
        await db.Listas.ExecuteDeleteAsync();
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();
}

[CollectionDefinition(Nome)]
public sealed class ColecaoComBanco : ICollectionFixture<BancoDeTeste>
{
    public const string Nome = "Postgres";
}

using MarvimCompras.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MarvimCompras.Tests;

/// <summary>As garantias que ficam no próprio Postgres, mesmo que o código falhe.</summary>
public class BancoTests(BancoDeTeste banco) : Conversa(banco)
{
    [Fact]
    public async Task As_migrations_cobrem_o_modelo_inteiro()
    {
        await using var db = Banco.NovoContexto();

        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task O_banco_recusa_duas_listas_com_o_mesmo_nome()
    {
        await using var db = Banco.NovoContexto();
        db.Listas.AddRange(NovaLista(), NovaLista());

        await RecusaPorRepeticao(db);
    }

    [Fact]
    public async Task O_banco_recusa_o_mesmo_item_pendente_duas_vezes()
    {
        await using var db = Banco.NovoContexto();
        db.Listas.Add(NovaLista(NovoItem(EstadoItem.Pendente), NovoItem(EstadoItem.Pendente)));

        await RecusaPorRepeticao(db);
    }

    [Fact]
    public async Task O_banco_aceita_o_mesmo_item_comprado_varias_vezes()
    {
        await using var db = Banco.NovoContexto();
        db.Listas.Add(NovaLista(NovoItem(EstadoItem.Comprado), NovoItem(EstadoItem.Comprado), NovoItem(EstadoItem.Pendente)));

        Assert.Equal(4, await db.SaveChangesAsync());
    }

    private static async Task RecusaPorRepeticao(ComprasDbContext db)
    {
        var erro = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(erro.InnerException).SqlState);
    }

    private static ListaDeCompras NovaLista(params Item[] itens) =>
        new() { Nome = "papelaria", CriadaEm = DateTimeOffset.UtcNow, Itens = [.. itens] };

    private static Item NovoItem(EstadoItem estado) =>
        new() { Texto = "cola", TextoNormalizado = "cola", Estado = estado, CriadoEm = DateTimeOffset.UtcNow };
}

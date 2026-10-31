namespace MarvimCompras.Data;

public class ListaDeCompras
{
    public int Id { get; set; }

    /// <summary>Nome da Lista: minúsculas, `a-z0-9_`, único.</summary>
    public required string Nome { get; set; }

    public DateTimeOffset CriadaEm { get; set; }

    public List<Item> Itens { get; set; } = [];
}

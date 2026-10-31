namespace MarvimCompras.Data;

public enum EstadoItem
{
    Pendente,
    Comprado,
}

public class Item
{
    public int Id { get; set; }

    public int ListaId { get; set; }

    public ListaDeCompras Lista { get; set; } = null!;

    /// <summary>O texto como o usuário escreveu.</summary>
    public required string Texto { get; set; }

    /// <summary>Usado para reconhecer um Item repetido entre os pendentes.</summary>
    public required string TextoNormalizado { get; set; }

    public EstadoItem Estado { get; set; } = EstadoItem.Pendente;

    public DateTimeOffset CriadoEm { get; set; }

    public DateTimeOffset? CompradoEm { get; set; }
}

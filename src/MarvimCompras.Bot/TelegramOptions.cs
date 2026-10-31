using System.ComponentModel.DataAnnotations;

namespace MarvimCompras.Bot;

/// <summary>Vem de user-secrets ou variáveis de ambiente (`Telegram__Token`, `Telegram__ChatId`), nunca do repositório.</summary>
public class TelegramOptions
{
    public const string Secao = "Telegram";

    [Required]
    public string Token { get; set; } = "";

    /// <summary>O único chat atendido; qualquer outro é ignorado em silêncio.</summary>
    public long ChatId { get; set; }
}

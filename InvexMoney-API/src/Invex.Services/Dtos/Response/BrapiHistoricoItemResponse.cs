using System.Text.Json.Serialization;

namespace Invex.Services.Dtos.Response;

public class BrapiHistoricoItemResponse
{
    [JsonPropertyName("date")]
    public long Date { get; set; }

    [JsonPropertyName("close")]
    public decimal? Close { get; set; }

    [JsonPropertyName("adjustedClose")]
    public decimal? AdjustedClose { get; set; }
}

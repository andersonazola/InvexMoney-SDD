namespace Invex.Services.Dtos.Response;

public class BrapiQuoteItemResponse
{
    public string Symbol { get; set; } = string.Empty;
    public string ShortName { get; set; } = string.Empty;
    public string? LongName { get; set; }
    public decimal? RegularMarketPrice { get; set; }
    public decimal? RegularMarketChangePercent { get; set; }
    public string? RegularMarketTime { get; set; }
    public List<BrapiHistoricoItemResponse>? HistoricalDataPrice { get; set; }
}

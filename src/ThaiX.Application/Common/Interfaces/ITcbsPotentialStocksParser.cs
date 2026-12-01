namespace ThaiX.Application.Common.Interfaces;

public interface ITcbsPotentialStocksParser
{
    IReadOnlyList<TcbsPotentialStockEntry> Parse(string html);
}

public sealed record TcbsPotentialStockEntry(string Ticker, string Url);

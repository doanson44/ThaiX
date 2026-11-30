using ThaiX.Application.Common.Interfaces;

namespace ThaiX.Infrastructure.ExternalApis.Parsing;

public sealed class TcbsPotentialStocksParserAdapter : ITcbsPotentialStocksParser
{
    public IReadOnlyList<TcbsPotentialStockEntry> Parse(string html) =>
        TcbsPotentialStocksParser.Parse(html)
            .Select(stock => new TcbsPotentialStockEntry(stock.Ticker, stock.Url))
            .ToArray();
}

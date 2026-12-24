using MediatR;
using ModelContextProtocol.Server;
using System.ComponentModel;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetCommodities;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetCryptocurrencies;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetCurrencies;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetInvestingVnIndexAnalysis;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetMarketDashboard;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetMexcContractTickerBySymbol;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetMexcSpotTicker24HrBySymbol;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetVnDirectChangePrices;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetYahooFinanceVix;

namespace ThaiX.Presentation.Mcp;

/// <summary>
/// Read-only MCP tools backed by existing public market-data queries.
/// </summary>
[McpServerToolType]
public static class MarketDataMcpTools
{
    [McpServerTool(ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get a combined market overview containing VIX, VNINDEX, Bitcoin, and gold analysis. Use this for a broad market snapshot before drilling into an individual market.")]
    public static Task<MarketDashboardResponse> GetMarketOverview(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetMarketDashboardQuery(), cancellationToken);

    [McpServerTool(ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get Vietnam market index price changes for VNINDEX, HNX, UPCOM, VN30, and VN30F1M. This is an index snapshot, not an individual-stock quote.")]
    public static Task<VnDirectChangePricesResponse> GetVietnamMarketIndices(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetVnDirectChangePricesQuery(), cancellationToken);

    [McpServerTool(ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get VNINDEX daily technical analysis, including OHLC, volume, EMA, RSI, ATR, trend, momentum, setup, signal, and historical closes.")]
    public static Task<InvestingVnIndexAnalysisResponse> GetVnIndexTechnicalAnalysis(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetInvestingVnIndexAnalysisQuery(), cancellationToken);

    [McpServerTool(ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get CBOE VIX volatility-index data, history, momentum, percentile, and regime analysis from the existing Yahoo Finance integration.")]
    public static Task<YahooFinanceVixResponse> GetVolatilityIndex(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetYahooFinanceVixQuery(), cancellationToken);

    [McpServerTool(ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get the current cryptocurrency market list from ThaiX's CafeF integration, including price, market cap, 24-hour volume, and 24-hour/7-day changes.")]
    public static Task<CryptocurrenciesResponse> GetCryptocurrencyPrices(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetCryptocurrenciesQuery(), cancellationToken);

    [McpServerTool(ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get commodity prices such as gold, silver, oil, metals, and agricultural products from ThaiX's CafeF integration.")]
    public static Task<CommoditiesResponse> GetCommodityPrices(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetCommoditiesQuery(), cancellationToken);

    [McpServerTool(ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get currency exchange-rate data such as USD, EUR, and GBP from ThaiX's CafeF integration.")]
    public static Task<CurrenciesResponse> GetCurrencyRates(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetCurrenciesQuery(), cancellationToken);

    [McpServerTool(ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get a single MEXC perpetual-contract ticker. Use an underscore symbol such as BTC_USDT or ETH_USDT.")]
    public static Task<MexcContractTickerBySymbolResponse> GetMexcContractTicker(
        [Description("MEXC contract symbol using underscore notation, for example BTC_USDT.")] string symbol,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetMexcContractTickerBySymbolQuery { Symbol = symbol }, cancellationToken);

    [McpServerTool(ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get a single MEXC spot-market 24-hour ticker, including last price, bid/ask, high/low, volume, and price change.")]
    public static Task<MexcSpotTicker24HrBySymbolResponse> GetMexcSpotTicker(
        [Description("MEXC spot symbol without separators, for example BTCUSDT or ETHUSDT.")] string symbol,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetMexcSpotTicker24HrBySymbolQuery { Symbol = symbol }, cancellationToken);
}

using MediatR;
using ModelContextProtocol.Server;
using System.ComponentModel;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetCommodities;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetCryptocurrencies;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetCurrencies;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetInvestingVnIndexAnalysis;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetMarketDashboard;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetMexcContractTickerBySymbol;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetMexcSpotTicker24Hr;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetMexcSpotTicker24HrBySymbol;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetVnDirectChangePrices;
using ThaiX.Application.Features.ExternalData.MarketData.Queries.GetYahooFinanceVix;

namespace ThaiX.Presentation.Mcp;

/// <summary>
/// Read-only MCP tools backed by existing public market-data queries.
/// </summary>
[McpServerToolType]
public sealed class MarketDataMcpTools
{
    [McpServerTool(Name = "get_market_overview", ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get a combined market overview containing VIX, VNINDEX, Bitcoin, and gold analysis. Use this for a broad market snapshot before drilling into an individual market.")]
    public static async Task<MarketDashboardResponse> GetMarketOverview(
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetMarketDashboardQuery(), cancellationToken);

        return response with
        {
            Vix = response.Vix with { History = response.Vix.History.TakeLast(30).ToArray() },
            VnIndex = response.VnIndex with { History = response.VnIndex.History.TakeLast(30).ToArray() },
            Bitcoin = response.Bitcoin with { History = response.Bitcoin.History.TakeLast(30).ToArray() },
            Gold = response.Gold with { History = response.Gold.History.TakeLast(30).ToArray() }
        };
    }

    [McpServerTool(Name = "get_vietnam_market_indices", ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get Vietnam market index price changes for VNINDEX, HNX, UPCOM, VN30, and VN30F1M. This is an index snapshot, not an individual-stock quote.")]
    public static Task<VnDirectChangePricesResponse> GetVietnamMarketIndices(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetVnDirectChangePricesQuery(), cancellationToken);

    [McpServerTool(Name = "get_vn_index_technical_analysis", ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get VNINDEX daily technical analysis, including OHLC, volume, EMA, RSI, ATR, trend, momentum, setup, signal, and historical closes.")]
    public static async Task<InvestingVnIndexAnalysisResponse> GetVnIndexTechnicalAnalysis(
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetInvestingVnIndexAnalysisQuery(), cancellationToken);
        return response with { History = response.History.TakeLast(60).ToArray() };
    }

    [McpServerTool(Name = "get_volatility_index", ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get CBOE VIX volatility-index data, history, momentum, percentile, and regime analysis from the existing Yahoo Finance integration.")]
    public static async Task<YahooFinanceVixResponse> GetVolatilityIndex(
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetYahooFinanceVixQuery(), cancellationToken);
        return response with { History = response.History.TakeLast(60).ToArray() };
    }

    [McpServerTool(Name = "get_cryptocurrency_prices", ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get the current cryptocurrency market list from ThaiX's CafeF integration, including price, market cap, 24-hour volume, and 24-hour/7-day changes.")]
    public static Task<CryptocurrenciesResponse> GetCryptocurrencyPrices(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetCryptocurrenciesQuery(), cancellationToken);

    [McpServerTool(Name = "get_commodity_prices", ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get commodity prices such as gold, silver, oil, metals, and agricultural products from ThaiX's CafeF integration.")]
    public static Task<CommoditiesResponse> GetCommodityPrices(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetCommoditiesQuery(), cancellationToken);

    [McpServerTool(Name = "get_currency_rates", ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get currency exchange-rate data such as USD, EUR, and GBP from ThaiX's CafeF integration.")]
    public static Task<CurrenciesResponse> GetCurrencyRates(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetCurrenciesQuery(), cancellationToken);

    [McpServerTool(Name = "get_mexc_contract_ticker", ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get a single MEXC perpetual-contract ticker. Use an underscore symbol such as BTC_USDT or ETH_USDT.")]
    public static Task<MexcContractTickerBySymbolResponse> GetMexcContractTicker(
        [Description("MEXC contract symbol using underscore notation, for example BTC_USDT.")] string symbol,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetMexcContractTickerBySymbolQuery { Symbol = symbol }, cancellationToken);

    [McpServerTool(Name = "get_mexc_spot_market_ranking", ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get the highest-ranked MEXC USDT spot markets using ThaiX CompositeScore. The score combines liquidity, momentum, broker/security quality, social activity, fundraising, circulating supply, token unlocks, and valuation overhang. Results are ordered by score descending; this is a research signal, not a trade recommendation.")]
    public static async Task<MexcSpotTicker24HrResponse> GetMexcSpotMarketRanking(
        IMediator mediator,
        CancellationToken cancellationToken,
        [Description("Number of top-ranked markets to return (1-50).")] int limit = 20)
    {
        var response = await mediator.Send(new GetMexcSpotTicker24HrQuery(), cancellationToken);
        return response with { Data = response.Data.Take(Math.Clamp(limit, 1, 50)).ToList() };
    }

    [McpServerTool(Name = "get_mexc_spot_ticker", ReadOnly = true, OpenWorld = true, Destructive = false, UseStructuredContent = true)]
    [Description("Get a single MEXC spot-market 24-hour ticker, including last price, bid/ask, high/low, volume, and price change.")]
    public static Task<MexcSpotTicker24HrBySymbolResponse> GetMexcSpotTicker(
        [Description("MEXC spot symbol without separators, for example BTCUSDT or ETHUSDT.")] string symbol,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        mediator.Send(new GetMexcSpotTicker24HrBySymbolQuery { Symbol = symbol }, cancellationToken);
}

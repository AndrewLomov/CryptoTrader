using System.Runtime.CompilerServices;
using CryptoTrader.Application.Abstractions.MarketData;
using CryptoTrader.Application.Configuration;
using CryptoTrader.Application.MarketData;
using CryptoTrader.Application.Paper;
using CryptoTrader.Domain.MarketData;
using CryptoTrader.Host.MarketData;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;

namespace CryptoTrader.IntegrationTests;

public sealed class IdleIngestionRetryTests
{
    [Fact]
    public async Task Empty_subscriptions_keep_retrying_pending_candles()
    {
        var scopes = new CountingScopeFactory(EmptyProcessor());
        var service = new CandleIngestionService(
            scopes,
            Options.Create(new MarketDataOptions { Subscriptions = [], StaleAfterSeconds = 180, DefaultTimeframes = ["1h"] }),
            Options.Create(new BybitOptions { Enabled = false, Symbols = [] }),
            TimeProvider.System,
            NullLogger<CandleIngestionService>.Instance,
            new MarketDataFeedHealth());

        await service.StartAsync(CancellationToken.None);
        try
        {
            var running = service.ExecuteTask ?? throw new InvalidOperationException("Candle ingestion did not start.");
            await Task.Delay(TimeSpan.FromMilliseconds(2500));
            running.IsCompleted.ShouldBeFalse();
            scopes.Created.ShouldBeGreaterThan(1);
        }
        finally
        {
            await service.StopAsync(CancellationToken.None);
            service.Dispose();
        }
    }

    private static CandleIngestionProcessor EmptyProcessor()
    {
        var coordinator = (PaperTradingCoordinator)RuntimeHelpers.GetUninitializedObject(typeof(PaperTradingCoordinator));
        return new CandleIngestionProcessor(
            new UnusedIntake(),
            new EmptyCheckpoint(),
            coordinator,
            TimeProvider.System,
            Options.Create(new MarketDataOptions { StaleAfterSeconds = 180, DefaultTimeframes = ["1h"] }),
            NullLogger<CandleIngestionProcessor>.Instance);
    }

    private sealed class CountingScopeFactory(CandleIngestionProcessor processor) : IServiceScopeFactory
    {
        public int Created { get; private set; }

        public IServiceScope CreateScope()
        {
            Created++;
            return new Scope(processor);
        }

        private sealed class Scope(CandleIngestionProcessor processor) : IServiceScope
        {
            public IServiceProvider ServiceProvider { get; } = new Provider(processor);

            public void Dispose()
            {
            }
        }

        private sealed class Provider(CandleIngestionProcessor processor) : IServiceProvider
        {
            public object? GetService(Type serviceType) =>
                serviceType == typeof(CandleIngestionProcessor) ? processor : null;
        }
    }

    private sealed class EmptyCheckpoint : ICandleConsumerCheckpoint
    {
        public Task<bool> MarkPendingAsync(Candle candle, string consumer, DateTimeOffset updatedAtUtc, CancellationToken cancellationToken) =>
            Task.FromResult(true);

        public Task MarkProcessedAsync(Candle candle, string consumer, DateTimeOffset updatedAtUtc, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task MarkSkippedAsync(Candle candle, string consumer, string reason, DateTimeOffset updatedAtUtc, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<Candle>> ListPendingCandlesAsync(string consumer, int limit, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Candle>>([]);
    }

    private sealed class UnusedIntake : ICandleIntake
    {
        public Task<bool> PersistPendingAsync(Candle candle, string consumer, DateTimeOffset updatedAtUtc, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Idle retry does not persist candles.");
    }
}

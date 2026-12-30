using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application.GiftCards;
using Payment.Domain.Wallets;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Xunit;
using Xunit.Abstractions;

namespace Payment.Tests.Integration.Checkout;

public class VersionedWallet : RelationalModelCustomizer
{
    public VersionedWallet(ModelCustomizerDependencies d) : base(d) { }
    public override void Customize(ModelBuilder b, DbContext c)
    {
        base.Customize(b, c);
        b.Entity<Wallet>().Property<uint>("xmin").IsRowVersion();
    }
}

public class TempN1Control : BaseIntegrationTest
{
    private readonly ITestOutputHelper _out;
    public TempN1Control(PaymentApiFactory f, ITestOutputHelper o) : base(f) { _out = o; }

    [Theory]
    [InlineData("sequential")]
    [InlineData("simultaneous")]
    [InlineData("simultaneous+xmin")]
    public async Task Control(string mode)
    {
        var buyer = WalletSeed.SinglePurchaseWallet.OwnerId;
        var barrier = new WalletSaveBarrier(buyer);
        using var host = Factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.ConfigureDbContext<PaymentDbContext>(o =>
        {
            if (mode != "sequential") o.AddInterceptors(barrier);
            if (mode.EndsWith("xmin")) o.ReplaceService<IModelCustomizer, VersionedWallet>()
                .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        })));
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Factory.CreateAccessToken(buyer, "explorer"));
        Task<HttpResponseMessage> Tour() => client.PostAsync("/api/payment/cart/checkout", null);
        Task<HttpResponseMessage> Card() => client.PostAsJsonAsync("/api/payment/gift-cards", new PurchaseGiftCardDto(DemoUsers.ThirdExplorer, 900m, ""));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var r = mode == "sequential" ? new[] { await Tour(), await Card() } : await Task.WhenAll(Tour(), Card());
        using var db = Factory.CreateContext<PaymentDbContext>();
        _out.WriteLine($"RESULT {mode}: status={string.Join(",", r.Select(x => (int)x.StatusCode))} read={string.Join(",", barrier.BalancesRead.Values)} "
            + $"balance={db.Wallets.Single(w => w.OwnerId == buyer).AvailableBalance} tours={db.Purchases.Count(p => p.BuyerId == buyer)} cards={db.GiftCards.Count(g => g.CreatorId == buyer)} ms={watch.ElapsedMilliseconds}");
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.TopUpRequests;

namespace Payment.Infrastructure.Persistence.TopUpRequests;

internal static class TopUpRequestConfiguration
{
    public static void ConfigureTopUpRequests(this ModelBuilder modelBuilder)
    {
        ConfigureTopUpRequest(modelBuilder.Entity<TopUpRequest>());
    }

    private static void ConfigureTopUpRequest(EntityTypeBuilder<TopUpRequest> builder)
    {
        builder.Property(topUpRequest => topUpRequest.Status).HasConversion<string>().HasMaxLength(20);

        // The whole record is one JSON column, null for a request waiting or decided before records existed.
        builder.OwnsOne(request => request.Decision, decision =>
        {
            decision.ToJson();
            decision.Property(entity => entity.DecidedBy).HasConversion<string>();

            decision.OwnsOne(entity => entity.Assessment, assessment =>
            {
                assessment.Property(entity => entity.Level).HasConversion<string>();

                assessment.OwnsMany(entity => entity.Signals, signal =>
                {
                    signal.Property(entity => entity.Kind).HasConversion<string>();
                    signal.Property(entity => entity.SkippedBecause).HasConversion<string>();
                });
            });
        });
    }
}

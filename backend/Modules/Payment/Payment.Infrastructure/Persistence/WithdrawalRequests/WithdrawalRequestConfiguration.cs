using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Payment.Domain.WithdrawalRequests;

namespace Payment.Infrastructure.Persistence.WithdrawalRequests;

internal static class WithdrawalRequestConfiguration
{
    public static void ConfigureWithdrawalRequests(this ModelBuilder modelBuilder)
    {
        ConfigureWithdrawalRequest(modelBuilder.Entity<WithdrawalRequest>());
    }

    private static void ConfigureWithdrawalRequest(EntityTypeBuilder<WithdrawalRequest> builder)
    {
        builder.Property(withdrawalRequest => withdrawalRequest.Status).HasConversion<string>().HasMaxLength(20);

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

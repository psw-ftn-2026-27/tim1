using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.Tours;

internal static class TourConfiguration
{
    public static void ConfigureTours(this ModelBuilder modelBuilder)
    {
        ConfigureTour(modelBuilder.Entity<Tour>());
    }

    private static void ConfigureTour(EntityTypeBuilder<Tour> builder)
    {
        builder.Property(tour => tour.Name).HasMaxLength(200);
        builder.Property(tour => tour.Difficulty).HasConversion<string>().HasMaxLength(20);
        builder.Property(tour => tour.Status).HasConversion<string>().HasMaxLength(20);

        builder.ComplexProperty(tour => tour.GroupSize);

        builder.OwnsMany(tour => tour.TransportTimes, transportTimes =>
        {
            transportTimes.ToJson();
            transportTimes.Property(time => time.Transport).HasConversion<string>();
        });

        builder.OwnsMany(tour => tour.Keypoints, keypoints =>
        {
            keypoints.ToJson();
            keypoints.Property(keypoint => keypoint.Id).ValueGeneratedNever();
            keypoints.Property(keypoint => keypoint.Name).HasMaxLength(200);
            keypoints.OwnsOne(keypoint => keypoint.Location);
        });

        builder.OwnsMany(tour => tour.Storypoints, storypoints =>
        {
            storypoints.ToJson();
            storypoints.Property(storypoint => storypoint.Id).ValueGeneratedNever();
            storypoints.Property(storypoint => storypoint.Kind).HasConversion<string>();
            storypoints.Property(storypoint => storypoint.Name).HasMaxLength(200);
            storypoints.OwnsOne(storypoint => storypoint.Location);
        });
    }
}

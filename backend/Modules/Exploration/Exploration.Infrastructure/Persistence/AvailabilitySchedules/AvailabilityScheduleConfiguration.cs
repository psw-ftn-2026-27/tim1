using Exploration.Domain.AvailabilitySchedules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.AvailabilitySchedules;

internal static class AvailabilityScheduleConfiguration
{
    public static void ConfigureAvailabilitySchedules(this ModelBuilder modelBuilder)
    {
        ConfigureAvailabilitySchedule(modelBuilder.Entity<AvailabilitySchedule>());
    }

    private static void ConfigureAvailabilitySchedule(EntityTypeBuilder<AvailabilitySchedule> builder)
    {
        builder.HasIndex(schedule => schedule.TourId).IsUnique();

        builder.OwnsMany(schedule => schedule.Keypoints, keypoints =>
        {
            keypoints.ToJson();
            keypoints.Property(keypoint => keypoint.Id).ValueGeneratedNever();
            keypoints.OwnsMany(keypoint => keypoint.WeeklyHours, hours =>
            {
                hours.Property(interval => interval.Day).HasConversion<string>();
            });
            keypoints.OwnsMany(keypoint => keypoint.Exceptions);
        });
    }
}

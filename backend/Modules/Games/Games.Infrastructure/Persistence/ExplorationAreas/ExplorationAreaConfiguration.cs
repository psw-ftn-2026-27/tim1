using Games.Domain.ExplorationAreas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.ExplorationAreas;

internal static class ExplorationAreaConfiguration
{
    public static void ConfigureExplorationAreas(this ModelBuilder modelBuilder)
    {
        ConfigureExplorationArea(modelBuilder.Entity<ExplorationArea>());
    }

    // The area stores no challenges: they are the published challenges inside its circle.
    private static void ConfigureExplorationArea(EntityTypeBuilder<ExplorationArea> builder)
    {
        builder.ToTable("ExplorationAreas");
        builder.Property(area => area.Status).HasConversion<string>().HasMaxLength(20);
        builder.ComplexProperty(area => area.Boundary, boundary => boundary.ComplexProperty(circle => circle.Center));
    }
}

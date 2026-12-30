using Games.Domain.FoodPlaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.FoodPlaces;

internal static class FoodPlaceConfiguration
{
    public static void ConfigureFoodPlaces(this ModelBuilder modelBuilder)
    {
        ConfigureFoodPlace(modelBuilder.Entity<FoodPlace>());
    }

    private static void ConfigureFoodPlace(EntityTypeBuilder<FoodPlace> builder)
    {
        builder.ToTable("FoodPlaces");
        builder.Property(place => place.Kind).HasConversion<string>().HasMaxLength(20);
        builder.ComplexProperty(place => place.Location);
        builder.PrimitiveCollection(place => place.Labels)
            .HasField("_labels")
            .ElementType(label => label.HasConversion<string>());
    }
}

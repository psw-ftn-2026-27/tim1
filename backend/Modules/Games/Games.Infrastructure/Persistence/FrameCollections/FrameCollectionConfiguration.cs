using Games.Domain.FrameCollections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.FrameCollections;

internal static class FrameCollectionConfiguration
{
    public static void ConfigureFrameCollections(this ModelBuilder modelBuilder)
    {
        ConfigureFrameCollection(modelBuilder.Entity<FrameCollection>());
    }

    private static void ConfigureFrameCollection(EntityTypeBuilder<FrameCollection> builder)
    {
        builder.HasIndex(collection => collection.PlayerId).IsUnique();

        builder.OwnsMany(collection => collection.TourFrames, frames =>
        {
            frames.ToTable("TourFrames");
            frames.WithOwner().HasForeignKey("FrameCollectionId");
            frames.HasKey("FrameCollectionId", nameof(TourFrame.TourId));
        });

        builder.Navigation(collection => collection.TourFrames).HasField("_tourFrames");
    }
}

using Games.Domain.Postcards;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Postcards;

internal static class PostcardConfiguration
{
    public static void ConfigurePostcards(this ModelBuilder modelBuilder)
    {
        ConfigurePostcard(modelBuilder.Entity<Postcard>());
    }

    private static void ConfigurePostcard(EntityTypeBuilder<Postcard> builder)
    {
        builder.HasIndex(postcard => postcard.SessionId).IsUnique();
        builder.HasIndex(postcard => new { postcard.OwnerId, postcard.CompletedAt, postcard.Id });
        builder.Property(postcard => postcard.FrameDesign).HasConversion<string>().HasMaxLength(16);
        builder.ComplexProperty(postcard => postcard.Crop);
        builder.ComplexProperty(postcard => postcard.Message,
            message => message.Property(value => value.Text).HasMaxLength(PostcardMessage.MaxLength));
    }
}

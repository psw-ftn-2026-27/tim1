using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Social.Domain.Scrapbooks;

namespace Social.Infrastructure.Persistence.Scrapbooks;

internal static class ScrapbookConfiguration
{
    public static void ConfigureScrapbooks(this ModelBuilder modelBuilder)
    {
        ConfigureScrapbook(modelBuilder.Entity<Scrapbook>());
    }

    // One scrapbook per user (P1). The items are JSON columns, because the content is always
    // replaced as a whole (P12).
    private static void ConfigureScrapbook(EntityTypeBuilder<Scrapbook> builder)
    {
        builder.Property(scrapbook => scrapbook.Id).ValueGeneratedNever();
        builder.HasIndex(scrapbook => scrapbook.UserId).IsUnique();

        builder.OwnsMany(scrapbook => scrapbook.Postcards, postcards =>
        {
            postcards.ToJson();
            postcards.OwnsOne(postcard => postcard.Placement);
            postcards.Navigation(postcard => postcard.Placement).IsRequired();
        });
        builder.OwnsMany(scrapbook => scrapbook.Notes, notes =>
        {
            notes.ToJson();
            notes.Property(note => note.Color).HasConversion<string>();
            notes.OwnsOne(note => note.Placement);
            notes.Navigation(note => note.Placement).IsRequired();
        });
        builder.OwnsMany(scrapbook => scrapbook.Stickers, stickers =>
        {
            stickers.ToJson();
            stickers.Property(sticker => sticker.Kind).HasConversion<string>();
            stickers.OwnsOne(sticker => sticker.Placement);
            stickers.Navigation(sticker => sticker.Placement).IsRequired();
        });
    }
}

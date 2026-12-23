using Exploration.Domain.LocationSearches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.LocationSearches;

internal static class LocationSearchConfiguration
{
    public static void ConfigureLocationSearches(this ModelBuilder modelBuilder)
    {
        ConfigureLocationSearch(modelBuilder.Entity<LocationSearch>());
    }

    private static void ConfigureLocationSearch(EntityTypeBuilder<LocationSearch> builder)
    {
        builder.OwnsOne(search => search.Area, area =>
        {
            area.ToJson();
            area.OwnsOne(searchArea => searchArea.Center);
        });

        builder.OwnsOne(search => search.Criteria, criteria =>
        {
            criteria.ToJson();
            criteria.PrimitiveCollection(searchCriteria => searchCriteria.Difficulties)
                .ElementType(difficulty => difficulty.HasConversion<string>());
            criteria.PrimitiveCollection(searchCriteria => searchCriteria.Transports)
                .ElementType(transport => transport.HasConversion<string>());
        });
    }
}

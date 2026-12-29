using Hospitality.Application;
using Hospitality.Domain.PartnershipApplications;
using Hospitality.Domain.Venues;
using Hospitality.Infrastructure.Persistence.PartnershipApplications;
using Hospitality.Infrastructure.Persistence.Venues;
using Microsoft.EntityFrameworkCore;

namespace Hospitality.Infrastructure.Persistence;

internal sealed class HospitalityDbContext : DbContext, IUnitOfWork
{
    public HospitalityDbContext(DbContextOptions<HospitalityDbContext> options) : base(options) { }

    public DbSet<PartnershipApplication> PartnershipApplications => Set<PartnershipApplication>();
    public DbSet<Venue> Venues => Set<Venue>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("hospitality");
        builder.ConfigurePartnershipApplications();
        builder.ConfigureVenues();
    }
}

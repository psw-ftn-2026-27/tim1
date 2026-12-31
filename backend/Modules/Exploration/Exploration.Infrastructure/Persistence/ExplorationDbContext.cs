using Exploration.Application;
using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.Images;
using Exploration.Domain.LocationSearches;
using Exploration.Domain.TourBookings;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.TourPreferences;
using Exploration.Domain.TourReviews;
using Exploration.Domain.Tours;
using Exploration.Domain.TourSurveys;
using Exploration.Domain.UserPositions;
using Exploration.Infrastructure.Persistence.AvailabilitySchedules;
using Exploration.Infrastructure.Persistence.Images;
using Exploration.Infrastructure.Persistence.LocationSearches;
using Exploration.Infrastructure.Persistence.TourBookings;
using Exploration.Infrastructure.Persistence.TourExecutions;
using Exploration.Infrastructure.Persistence.TourPreferences;
using Exploration.Infrastructure.Persistence.TourReviews;
using Exploration.Infrastructure.Persistence.Tours;
using Exploration.Infrastructure.Persistence.TourSurveys;
using Exploration.Infrastructure.Persistence.UserPositions;
using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Search;

namespace Exploration.Infrastructure.Persistence;

internal sealed class ExplorationDbContext : DbContext, IUnitOfWork
{
    public ExplorationDbContext(DbContextOptions<ExplorationDbContext> options) : base(options) { }

    public DbSet<Tour> Tours => Set<Tour>();
    public DbSet<TourPreference> TourPreferences => Set<TourPreference>();
    public DbSet<Image> Images => Set<Image>();
    public DbSet<UserPosition> UserPositions => Set<UserPosition>();
    public DbSet<TourExecution> TourExecutions => Set<TourExecution>();
    public DbSet<LocationSearch> LocationSearches => Set<LocationSearch>();
    public DbSet<TourReview> TourReviews => Set<TourReview>();
    public DbSet<TourSurvey> TourSurveys => Set<TourSurvey>();
    public DbSet<AvailabilitySchedule> AvailabilitySchedules => Set<AvailabilitySchedule>();
    public DbSet<TourBooking> TourBookings => Set<TourBooking>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("exploration");
        builder.UseSmartSearch();
        builder.ConfigureTours();
        builder.ConfigureTourPreferences();
        builder.ConfigureImages();
        builder.ConfigureUserPositions();
        builder.ConfigureTourExecutions();
        builder.ConfigureLocationSearches();
        builder.ConfigureTourReviews();
        builder.ConfigureTourSurveys();
        builder.ConfigureAvailabilitySchedules();
        builder.ConfigureTourBookings();
    }
}

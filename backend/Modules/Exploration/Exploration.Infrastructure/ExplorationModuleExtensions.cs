using Exploration.Application;
using Exploration.Application.AvailabilitySchedules;
using Exploration.Application.DeparturePlanning;
using Exploration.Application.Images;
using Exploration.Application.KeypointAuthoring;
using Exploration.Application.KeypointAvailabilityEditing;
using Exploration.Application.KeypointVenueLinking;
using Exploration.Application.ImageUpload;
using Exploration.Application.LegStoryAuthoring;
using Exploration.Application.LocationSearches;
using Exploration.Application.StorypointAuthoring;
using Exploration.Application.TourAuthoring;
using Exploration.Application.TourBookings;
using Exploration.Application.TourBrowsing;
using Exploration.Application.TourExecuting;
using Exploration.Application.TourExecutions;
using Exploration.Application.TourPreferenceEditing;
using Exploration.Application.TourReviewing;
using Exploration.Application.TourScheduling;
using Exploration.Application.TourReviews;
using Exploration.Application.TourSearching;
using Exploration.Application.TourStatistics;
using Exploration.Application.TourSurveyAuthoring;
using Exploration.Application.TourSurveyResponding;
using Exploration.Application.TourSurveyResults;
using Exploration.Application.TourSurveys;
using Exploration.Application.TourPreferences;
using Exploration.Application.Tours;
using Exploration.Infrastructure.Images;
using Exploration.Application.UserPositioning;
using Exploration.Application.UserPositions;
using Exploration.Contracts;
using Exploration.Infrastructure.Persistence;
using Exploration.Infrastructure.Persistence.AvailabilitySchedules;
using Exploration.Infrastructure.Persistence.Images;
using Exploration.Infrastructure.Persistence.LocationSearches;
using Exploration.Domain.AvailabilitySchedules;
using Exploration.Domain.TourBookings;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.TourReviews;
using Exploration.Infrastructure.Persistence.TourBookings;
using Exploration.Infrastructure.Persistence.TourExecutions;
using Exploration.Infrastructure.Persistence.TourReviews;
using Exploration.Infrastructure.Persistence.TourSurveys;
using Exploration.Infrastructure.Persistence.TourPreferences;
using Exploration.Infrastructure.Persistence.Tours;
using Exploration.Infrastructure.Persistence.UserPositions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Search.Contracts;
using Shared.Infrastructure;

namespace Exploration.Infrastructure;

public static class ExplorationModuleExtensions
{
    public static IServiceCollection AddExplorationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<ExplorationDbContext>(configuration, "exploration");
        services.AddHostedService<ExplorationModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<ExplorationMapperProfile>());

        services.AddScoped<ITourRepository, TourRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<ExplorationDbContext>());
        services.AddScoped<ITourReadRepository, TourReadRepository>();

        services.AddScoped<IImageRepository, ImageRepository>();
        services.AddScoped<IImageReadRepository, ImageReadRepository>();
        services.AddSingleton<IImageProcessor, ImageProcessorAdapter>();
        services.AddSingleton<IImageStorage, ImageStorageAdapter>();

        services.AddScoped<ITourPreferenceRepository, TourPreferenceRepository>();
        services.AddScoped<ITourPreferenceReadRepository, TourPreferenceReadRepository>();
        services.AddScoped<IUserPositionRepository, UserPositionRepository>();
        services.AddScoped<IUserPositionReadRepository, UserPositionReadRepository>();
        services.AddScoped<ITourExecutionRepository, TourExecutionRepository>();
        services.AddScoped<ITourExecutionReadRepository, TourExecutionReadRepository>();
        services.AddScoped<TourExecutionStarter>();
        services.AddScoped<DeparturePlanner>();
        services.AddScoped<ILocationSearchRepository, LocationSearchRepository>();
        services.AddScoped<ITourReviewRepository, TourReviewRepository>();
        services.AddScoped<ITourReviewReadRepository, TourReviewReadRepository>();
        services.AddScoped<TourReviewWriter>();
        services.AddScoped<TourRatingCalculator>();
        services.AddScoped<ITourSurveyRepository, TourSurveyRepository>();
        services.AddScoped<ITourSurveyReadRepository, TourSurveyReadRepository>();
        services.AddScoped<IAvailabilityScheduleRepository, AvailabilityScheduleRepository>();
        services.AddScoped<IAvailabilityScheduleReadRepository, AvailabilityScheduleReadRepository>();
        services.AddScoped<ITourBookingRepository, TourBookingRepository>();
        services.AddScoped<TourBookingPlanner>();

        services.AddScoped<TourAuthoringService>();
        services.AddScoped<TourAuthoringQueries>();
        services.AddScoped<KeypointAuthoringService>();
        services.AddScoped<KeypointAuthoringQueries>();
        services.AddScoped<KeypointVenueLinkingService>();
        services.AddScoped<KeypointVenueLinkingQueries>();
        services.AddScoped<LegStoryAuthoringService>();
        services.AddScoped<StorypointAuthoringService>();
        services.AddScoped<StorypointAuthoringQueries>();
        services.AddScoped<ImageUploadService>();
        services.AddScoped<TourBrowsingService>();
        services.AddScoped<TourBrowsingQueries>();
        services.AddScoped<TourPreferenceEditingService>();
        services.AddScoped<TourPreferenceEditingQueries>();
        services.AddScoped<UserPositioningService>();
        services.AddScoped<UserPositioningQueries>();
        services.AddScoped<TourExecutingService>();
        services.AddScoped<TourExecutingQueries>();
        services.AddScoped<TourStatisticsQueries>();
        services.AddScoped<TourReviewingService>();
        services.AddScoped<TourReviewingQueries>();
        services.AddScoped<TourSurveyAuthoringService>();
        services.AddScoped<TourSurveyAuthoringQueries>();
        services.AddScoped<TourSurveyRespondingService>();
        services.AddScoped<TourSurveyRespondingQueries>();
        services.AddScoped<TourSurveyResultsQueries>();
        services.AddScoped<KeypointAvailabilityEditingService>();
        services.AddScoped<KeypointAvailabilityEditingQueries>();
        services.AddScoped<DeparturePlanningQueries>();
        services.AddScoped<TourSchedulingService>();
        services.AddScoped<TourSchedulingQueries>();
        services.AddScoped<IExplorationApi, ExplorationApi>();
        services.AddScoped<ISearchSource, TourSearchSource>();

        return services;
    }
}

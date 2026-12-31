using Hospitality.Application;
using Hospitality.Application.PartnershipApplications;
using Hospitality.Application.PartnershipApplying;
using Hospitality.Application.PartnershipReview;
using Hospitality.Application.VenueCapacityEditing;
using Hospitality.Application.VenueNoticeReviewing;
using Hospitality.Application.VenueOverview;
using Hospitality.Application.Venues;
using Hospitality.Contracts;
using Hospitality.Infrastructure.Emails;
using Hospitality.Infrastructure.Persistence;
using Hospitality.Infrastructure.Persistence.PartnershipApplications;
using Hospitality.Infrastructure.Persistence.Venues;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure;

namespace Hospitality.Infrastructure;

public static class HospitalityModuleExtensions
{
    public static IServiceCollection AddHospitalityModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<HospitalityDbContext>(configuration, "hospitality");
        services.AddHostedService<HospitalityModuleInitializer>();

        AddRepositories(services);
        AddUseCases(services);

        services.AddScoped<IApplicationMailer, ApplicationMailer>();
        services.AddScoped<IHospitalityApi, HospitalityApi>();

        return services;
    }

    private static void AddRepositories(IServiceCollection services)
    {
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<HospitalityDbContext>());
        services.AddScoped<IPartnershipApplicationRepository, PartnershipApplicationRepository>();
        services.AddScoped<IPartnershipApplicationReadRepository, PartnershipApplicationReadRepository>();
        services.AddScoped<IVenueRepository, VenueRepository>();
        services.AddScoped<IVenueReadRepository, VenueReadRepository>();
    }

    private static void AddUseCases(IServiceCollection services)
    {
        services.AddScoped<PartnershipApplyingService>();
        services.AddScoped<PartnershipReviewService>();
        services.AddScoped<PartnershipReviewQueries>();
        services.AddScoped<VenueOverviewQueries>();
        services.AddScoped<VenueCapacityEditingService>();
        services.AddScoped<VenueNoticeReviewingService>();
        services.AddScoped<VenueNoticeReviewingQueries>();
    }
}

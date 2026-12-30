using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notifications.Contracts;
using Search.Contracts;
using Social.Application.BlogSearching;
using Social.Application.ClubSearching;
using Shared.Infrastructure;
using Social.Application;
using Social.Application.BlogAuthoring;
using Social.Application.BlogCommenting;
using Social.Application.BlogReading;
using Social.Application.BlogVoting;
using Social.Application.ClubBrowsing;
using Social.Application.Blogs;
using Social.Application.ClubInviting;
using Social.Application.ClubManagement;
using Social.Application.ClubMembership;
using Social.Application.ClubRoles;
using Social.Application.Clubs;
using Social.Application.FollowManagement;
using Social.Application.FollowRequesting;
using Social.Application.FollowRequests;
using Social.Application.Images;
using Social.Application.PostcardViewing;
using Social.Application.ProfileEditing;
using Social.Application.ProfileViewing;
using Social.Application.ScrapbookArranging;
using Social.Application.Scrapbooks;
using Social.Application.ScrapbookViewing;
using Social.Application.TravelViewing;
using Social.Application.UserProfiles;
using Social.Infrastructure.Images;
using Social.Infrastructure.Persistence;
using Social.Infrastructure.Persistence.Blogs;
using Social.Infrastructure.Persistence.Clubs;
using Social.Infrastructure.Persistence.FollowRequests;
using Social.Infrastructure.Persistence.Images;
using Social.Infrastructure.Persistence.Scrapbooks;
using Social.Infrastructure.Persistence.UserProfiles;

namespace Social.Infrastructure;

public static class SocialModuleExtensions
{
    public static IServiceCollection AddSocialModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<SocialDbContext>(configuration, "social");
        services.AddHostedService<SocialModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<SocialMapperProfile>());

        services.AddScoped<IBlogRepository, BlogRepository>();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<SocialDbContext>());
        services.AddScoped<IBlogReadRepository, BlogReadRepository>();
        services.AddScoped<IClubRepository, ClubRepository>();
        services.AddScoped<IClubReadRepository, ClubReadRepository>();
        services.AddScoped<ISearchSource, BlogSearchSource>();
        services.AddScoped<ISearchSource, ClubSearchSource>();
        services.AddScoped<IImageRepository, ImageRepository>();
        services.AddScoped<IImageReadRepository, ImageReadRepository>();
        services.AddSingleton<IImageProcessor, ImageProcessorAdapter>();
        services.AddSingleton<IImageStorage, ImageStorageAdapter>();

        services.AddScoped<IFollowRequestRepository, FollowRequestRepository>();
        services.AddScoped<IFollowRequestReadRepository, FollowRequestReadRepository>();
        services.AddScoped<IUserProfileRepository, UserProfileRepository>();
        services.AddScoped<IUserProfileReadRepository, UserProfileReadRepository>();
        services.AddScoped<IScrapbookRepository, ScrapbookRepository>();
        services.AddScoped<IScrapbookReadRepository, ScrapbookReadRepository>();

        services.AddScoped<BlogAuthoringService>();
        services.AddScoped<BlogAuthoringQueries>();
        services.AddScoped<BlogReadingQueries>();
        services.AddScoped<BlogCommentingService>();
        services.AddScoped<BlogVotingService>();
        services.AddScoped<ClubManagementService>();
        services.AddScoped<ClubManagementQueries>();
        services.AddScoped<ClubBrowsingQueries>();
        services.AddScoped<ClubMembershipService>();
        services.AddScoped<ClubMembershipQueries>();
        services.AddScoped<ClubInvitingService>();
        services.AddScoped<INotificationActionHandler, ClubInvitationActionHandler>();
        services.AddScoped<ClubInvitingQueries>();
        services.AddScoped<ClubRolesService>();
        services.AddScoped<FollowRequestingService>();
        services.AddScoped<INotificationActionHandler, FollowRequestActionHandler>();
        services.AddScoped<FollowRequestingQueries>();
        services.AddScoped<FollowManagementService>();
        services.AddScoped<FollowManagementQueries>();
        services.AddScoped<ProfileEditingService>();
        services.AddScoped<ProfileViewingQueries>();
        services.AddScoped<TravelViewingQueries>();
        services.AddScoped<PostcardViewingQueries>();
        services.AddScoped<ScrapbookArrangingService>();
        services.AddScoped<ScrapbookViewingQueries>();

        return services;
    }
}

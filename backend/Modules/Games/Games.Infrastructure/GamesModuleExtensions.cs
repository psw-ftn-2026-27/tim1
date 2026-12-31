using Games.Application;
using Games.Application.ChallengeImages;
using Games.Application.ChallengeOverview;
using Games.Application.ChallengeSearching;
using Games.Application.Images;
using Games.Application.LocationChallengeAttempts;
using Games.Application.LocationChallengeManagement;
using Games.Application.LocationChallenges;
using Games.Application.LocationChallengeSolving;
using Games.Application.ChallengeCompletions;
using Games.Application.ChallengeExploration;
using Games.Application.ExplorableChallenges;
using Games.Application.ExplorationAreaManagement;
using Games.Application.ExplorationAreas;
using Games.Application.FoodPlaceManagement;
using Games.Application.FoodPlaces;
using Games.Application.FrameCollections;
using Games.Application.GastroChallengeBrowsing;
using Games.Application.GastroChallengeEntries;
using Games.Application.GastroChallengeManagement;
using Games.Application.GastroChallengeRanking;
using Games.Application.GastroChallenges;
using Games.Application.GastroChallengeTasting;
using Games.Application.GuessingRounds;
using Games.Application.PlaceInterest;
using Games.Application.PlayerExplorations;
using Games.Application.PlayerProgresses;
using Games.Application.PostcardPhotos;
using Games.Application.Postcards;
using Games.Application.QuizAttempts;
using Games.Application.QuestImages;
using Games.Application.QuestLocationChallenges;
using Games.Application.QuestManagement;
using Games.Application.QuestReview;
using Games.Application.QuestAttempts;
using Games.Application.QuestPlaying;
using Games.Application.QuestAnalytics;
using Games.Infrastructure.Persistence.QuestAttempts;
using Games.Application.Quests;
using Games.Domain.Quests;
using Games.Infrastructure.Persistence.QuestLocationChallenges;
using Games.Infrastructure.Persistence.Quests;
using Games.Application.QuizManagement;
using Games.Application.QuizPlaying;
using Games.Application.Quizzes;
using Games.Application.SecretRestaurant;
using Games.Application.SocialChallengeExecutions;
using Games.Application.SocialChallengeManagement;
using Games.Application.SocialChallengeParticipation;
using Games.Application.SocialChallenges;
using Games.Application.TastingLogs;
using Games.Application.TourRewards;
using Games.Contracts;
using Games.Domain.Compasses;
using Games.Domain.ExplorationAreas;
using Games.Domain.GastroChallenges;
using Games.Domain.GuessingRounds;
using Games.Domain.LocationChallengeAttempts;
using Games.Domain.QuizAttempts;
using Games.Domain.SocialChallengeExecutions;
using Games.Infrastructure.Images;
using Games.Infrastructure.Persistence;
using Games.Infrastructure.Persistence.ChallengeCompletions;
using Games.Infrastructure.Persistence.ChallengeOverview;
using Games.Infrastructure.Persistence.ChallengeSearching;
using Games.Infrastructure.Persistence.ExplorableChallenges;
using Games.Infrastructure.Persistence.ExplorationAreas;
using Games.Infrastructure.Persistence.FoodPlaces;
using Games.Infrastructure.Persistence.FrameCollections;
using Games.Infrastructure.Persistence.GastroChallenges;
using Games.Infrastructure.Persistence.GuessingRounds;
using Games.Infrastructure.Persistence.PlayerExplorations;
using Games.Infrastructure.Persistence.PlayerProgresses;
using Games.Infrastructure.Persistence.Postcards;
using Games.Infrastructure.Persistence.Images;
using Games.Infrastructure.Persistence.LocationChallengeAttempts;
using Games.Infrastructure.Persistence.LocationChallenges;
using Games.Infrastructure.Persistence.QuizAttempts;
using Games.Infrastructure.Persistence.Quizzes;
using Games.Infrastructure.Persistence.SocialChallengeExecutions;
using Games.Infrastructure.Persistence.SocialChallenges;
using Games.Infrastructure.Persistence.TastingLogs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Search.Contracts;
using Shared.Infrastructure;

namespace Games.Infrastructure;

public static class GamesModuleExtensions
{
    public static IServiceCollection AddGamesModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<GamesDbContext>(configuration, "games");
        services.AddHostedService<GamesModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<GamesMapperProfile>());

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<GamesDbContext>());
        services.AddScoped<ISocialChallengeRepository, SocialChallengeRepository>();
        services.AddScoped<ISocialChallengeReadRepository, SocialChallengeReadRepository>();

        services.AddScoped<SocialChallengeManagementService>();
        services.AddScoped<SocialChallengeManagementQueries>();
        services.AddScoped<ISocialChallengeExecutionRepository, SocialChallengeExecutionRepository>();
        services.AddScoped<SocialChallengeParticipationRules>();
        services.AddScoped<SocialChallengeParticipationService>();
        services.AddScoped<SocialChallengeParticipationQueries>();

        services.AddScoped<IQuestRepository, QuestRepository>();
        services.AddScoped<IQuestReadRepository, QuestReadRepository>();
        services.AddScoped<IQuestLocationChallengeRepository, QuestLocationChallengeRepository>();
        services.AddScoped<QuestReview>();
        services.AddScoped<QuestReviewService>();
        services.AddScoped<QuestReviewQueries>();
        services.AddScoped<IQuestAttemptRepository, QuestAttemptRepository>();
        services.AddScoped<IQuestAttemptReadRepository, QuestAttemptReadRepository>();
        services.AddScoped<QuestPlayingService>();
        services.AddScoped<QuestPlayingQueries>();
        services.AddScoped<QuestAnalyticsCalculator>();
        services.AddScoped<QuestAnalyticsQueries>();
        services.AddScoped<QuestManagementService>();
        services.AddScoped<QuestManagementQueries>();
        services.AddScoped<QuestImagesService>();
        services.AddScoped<QuestImagesQueries>();

        services.AddScoped<IQuizRepository, QuizRepository>();
        services.AddScoped<IQuizReadRepository, QuizReadRepository>();
        services.AddScoped<QuizManagementService>();
        services.AddScoped<QuizManagementQueries>();
        services.AddScoped<IChallengeOverviewReadRepository, ChallengeOverviewReadRepository>();
        services.AddScoped<ChallengeOverviewQueries>();
        services.AddScoped<IChallengeSearchReadRepository, ChallengeSearchReadRepository>();
        services.AddScoped<ISearchSource, ChallengeSearchSource>();

        services.AddScoped<ILocationChallengeRepository, LocationChallengeRepository>();
        services.AddScoped<ILocationChallengeReadRepository, LocationChallengeReadRepository>();
        services.AddScoped<LocationChallengeManagementService>();
        services.AddScoped<LocationChallengeManagementQueries>();

        services.AddScoped<IImageRepository, ImageRepository>();
        services.AddScoped<IImageReadRepository, ImageReadRepository>();
        services.AddSingleton<IImageProcessor, ImageProcessorAdapter>();
        services.AddSingleton<IImageStorage, ImageStorageAdapter>();
        services.AddScoped<ChallengeImagesService>();
        services.AddScoped<ChallengeImagesQueries>();
        services.AddScoped<IQuizAttemptRepository, QuizAttemptRepository>();
        services.AddScoped<IChallengeCompletionRepository, ChallengeCompletionRepository>();
        services.AddScoped<IChallengeCompletionReadRepository, ChallengeCompletionReadRepository>();
        services.AddScoped<QuizActivation>();
        services.AddScoped<QuizAnswering>();
        services.AddScoped<QuizPlayingService>();
        services.AddScoped<QuizPlayingQueries>();

        services.AddScoped<ILocationChallengeAttemptRepository, LocationChallengeAttemptRepository>();
        services.AddScoped<ILocationChallengeAttemptReadRepository, LocationChallengeAttemptReadRepository>();
        services.AddScoped<LocationChallengeActivation>();
        services.AddScoped<LocationDiscovery>();
        services.AddScoped<LocationChallengeSolvingService>();
        services.AddScoped<LocationChallengeSolvingQueries>();

        services.AddScoped<IExplorableChallengeReadRepository, ExplorableChallengeReadRepository>();
        services.AddScoped<IExplorationAreaRepository, ExplorationAreaRepository>();
        services.AddScoped<IExplorationAreaReadRepository, ExplorationAreaReadRepository>();
        services.AddScoped<IPlayerExplorationRepository, PlayerExplorationRepository>();
        services.AddScoped<Compass>();
        services.AddScoped<AreaProgressCalculator>();
        services.AddScoped<AreaLeaderboardCalculator>();
        services.AddScoped<AreaStatisticsCalculator>();
        services.AddScoped<ExplorationAreaManagementService>();
        services.AddScoped<ExplorationAreaManagementQueries>();
        services.AddScoped<ChallengeExplorationService>();
        services.AddScoped<ChallengeExplorationQueries>();

        services.AddScoped<IFoodPlaceRepository, FoodPlaceRepository>();
        services.AddScoped<IFoodPlaceReadRepository, FoodPlaceReadRepository>();
        services.AddScoped<IGuessingRoundRepository, GuessingRoundRepository>();
        services.AddScoped<IGuessingRoundReadRepository, GuessingRoundReadRepository>();
        services.AddSingleton<IImageCropper, ImageCropperAdapter>();
        services.AddScoped<SecretPlaceSelection>();
        services.AddScoped<DishComparison>();
        services.AddScoped<PlaceArrival>();
        services.AddScoped<PlaceInterestCalculator>();
        services.AddScoped<FoodPlaceManagementService>();
        services.AddScoped<PlaceInterestQueries>();
        services.AddScoped<SecretRestaurantService>();
        services.AddScoped<SecretRestaurantQueries>();

        services.AddScoped<IGastroChallengeRepository, GastroChallengeRepository>();
        services.AddScoped<IGastroChallengeReadRepository, GastroChallengeReadRepository>();
        services.AddScoped<GastroChallengeManagementService>();
        services.AddScoped<GastroChallengeBrowsingQueries>();
        services.AddScoped<ChallengeEntryPolicy>();
        services.AddScoped<GastroChallengeEntriesService>();
        services.AddScoped<GastroChallengeEntriesQueries>();
        services.AddScoped<ITastingLogRepository, TastingLogRepository>();
        services.AddScoped<ITastingLogReadRepository, TastingLogReadRepository>();
        services.AddScoped<GastroChallengeTastingService>();
        services.AddScoped<GastroChallengeTastingQueries>();
        services.AddScoped<GastroRankingCalculator>();
        services.AddScoped<GastroChallengeRankingQueries>();

        services.AddScoped<IGamesApi, GamesApi>();

        services.AddScoped<IPlayerProgressRepository, PlayerProgressRepository>();
        services.AddScoped<IPlayerProgressReadRepository, PlayerProgressReadRepository>();
        services.AddScoped<IFrameCollectionRepository, FrameCollectionRepository>();
        services.AddScoped<TourRewardsService>();
        services.AddScoped<TourRewardsQueries>();

        services.AddScoped<IPostcardRepository, PostcardRepository>();
        services.AddScoped<IPostcardReadRepository, PostcardReadRepository>();
        services.AddScoped<PostcardsService>();
        services.AddScoped<PostcardsQueries>();
        services.AddScoped<PostcardPhotosService>();
        services.AddScoped<PostcardPhotosQueries>();

        return services;
    }
}

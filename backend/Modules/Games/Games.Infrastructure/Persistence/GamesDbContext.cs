using Games.Application;
using Games.Domain.Images;
using Games.Domain.LocationChallengeAttempts;
using Games.Domain.LocationChallenges;
using Games.Domain.ChallengeCompletions;
using Games.Domain.ExplorationAreas;
using Games.Domain.FoodPlaces;
using Games.Domain.FrameCollections;
using Games.Domain.GastroChallenges;
using Games.Domain.GuessingRounds;
using Games.Domain.PlayerExplorations;
using Games.Domain.PlayerProgresses;
using Games.Domain.Postcards;
using Games.Domain.QuizAttempts;
using Games.Domain.Quizzes;
using Games.Domain.QuestLocationChallenges;
using Games.Domain.Quests;
using Games.Domain.QuestAttempts;
using Games.Infrastructure.Persistence.QuestAttempts;
using Games.Infrastructure.Persistence.QuestLocationChallenges;
using Games.Infrastructure.Persistence.Quests;
using Games.Domain.SocialChallengeExecutions;
using Games.Domain.SocialChallenges;
using Games.Domain.TastingLogs;
using Games.Infrastructure.Persistence.Images;
using Games.Infrastructure.Persistence.LocationChallengeAttempts;
using Games.Infrastructure.Persistence.LocationChallenges;
using Games.Infrastructure.Persistence.ChallengeCompletions;
using Games.Infrastructure.Persistence.ExplorationAreas;
using Games.Infrastructure.Persistence.FoodPlaces;
using Games.Infrastructure.Persistence.FrameCollections;
using Games.Infrastructure.Persistence.GastroChallenges;
using Games.Infrastructure.Persistence.GuessingRounds;
using Games.Infrastructure.Persistence.PlayerExplorations;
using Games.Infrastructure.Persistence.PlayerProgresses;
using Games.Infrastructure.Persistence.Postcards;
using Games.Infrastructure.Persistence.QuizAttempts;
using Games.Infrastructure.Persistence.Quizzes;
using Games.Infrastructure.Persistence.SocialChallengeExecutions;
using Games.Infrastructure.Persistence.SocialChallenges;
using Games.Infrastructure.Persistence.TastingLogs;
using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Search;

namespace Games.Infrastructure.Persistence;

internal sealed class GamesDbContext : DbContext, IUnitOfWork
{
    public GamesDbContext(DbContextOptions<GamesDbContext> options) : base(options) { }

    public DbSet<SocialChallenge> SocialChallenges => Set<SocialChallenge>();
    public DbSet<SocialChallengeExecution> SocialChallengeExecutions => Set<SocialChallengeExecution>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Quest> Quests => Set<Quest>();
    public DbSet<QuestAttempt> QuestAttempts => Set<QuestAttempt>();
    public DbSet<QuestLocationChallenge> QuestLocationChallenges => Set<QuestLocationChallenge>();
    public DbSet<LocationChallenge> LocationChallenges => Set<LocationChallenge>();
    public DbSet<Image> Images => Set<Image>();
    public DbSet<LocationChallengeAttempt> LocationChallengeAttempts => Set<LocationChallengeAttempt>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<ChallengeCompletion> ChallengeCompletions => Set<ChallengeCompletion>();
    public DbSet<ExplorationArea> ExplorationAreas => Set<ExplorationArea>();
    public DbSet<PlayerExploration> PlayerExplorations => Set<PlayerExploration>();
    public DbSet<FoodPlace> FoodPlaces => Set<FoodPlace>();
    public DbSet<GuessingRound> GuessingRounds => Set<GuessingRound>();
    public DbSet<GastroChallenge> GastroChallenges => Set<GastroChallenge>();
    public DbSet<TastingLog> TastingLogs => Set<TastingLog>();
    public DbSet<PlayerProgress> PlayerProgresses => Set<PlayerProgress>();
    public DbSet<FrameCollection> FrameCollections => Set<FrameCollection>();
    public DbSet<Postcard> Postcards => Set<Postcard>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("games");
        builder.UseSmartSearch();
        builder.ConfigureSocialChallenges();
        builder.ConfigureSocialChallengeExecutions();
        builder.ConfigureQuizzes();
        builder.ConfigureQuests();
        builder.ConfigureQuestAttempts();
        builder.ConfigureQuestLocationChallenges();
        builder.ConfigureLocationChallenges();
        builder.ConfigureImages();
        builder.ConfigureLocationChallengeAttempts();
        builder.ConfigureQuizAttempts();
        builder.ConfigureChallengeCompletions();
        builder.ConfigureExplorationAreas();
        builder.ConfigurePlayerExplorations();
        builder.ConfigureFoodPlaces();
        builder.ConfigureGuessingRounds();
        builder.ConfigureGastroChallenges();
        builder.ConfigureTastingLogs();
        builder.ConfigurePlayerProgresses();
        builder.ConfigureFrameCollections();
        builder.ConfigurePostcards();
    }
}

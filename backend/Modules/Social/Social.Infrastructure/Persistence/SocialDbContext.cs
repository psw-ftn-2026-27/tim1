using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Search;
using Social.Application;
using Social.Domain.Blogs;
using Social.Domain.Clubs;
using Social.Domain.FollowRequests;
using Social.Domain.Images;
using Social.Domain.Scrapbooks;
using Social.Domain.UserProfiles;
using Social.Infrastructure.Persistence.Blogs;
using Social.Infrastructure.Persistence.Clubs;
using Social.Infrastructure.Persistence.FollowRequests;
using Social.Infrastructure.Persistence.Images;
using Social.Infrastructure.Persistence.Scrapbooks;
using Social.Infrastructure.Persistence.UserProfiles;

namespace Social.Infrastructure.Persistence;

internal sealed class SocialDbContext : DbContext, IUnitOfWork
{
    public SocialDbContext(DbContextOptions<SocialDbContext> options) : base(options) { }

    public DbSet<Blog> Blogs => Set<Blog>();
    public DbSet<Club> Clubs => Set<Club>();
    public DbSet<Image> Images => Set<Image>();
    public DbSet<FollowRequest> FollowRequests => Set<FollowRequest>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<Scrapbook> Scrapbooks => Set<Scrapbook>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("social");
        builder.UseSmartSearch();
        builder.ConfigureBlogs();
        builder.ConfigureClubs();
        builder.ConfigureImages();
        builder.ConfigureFollowRequests();
        builder.ConfigureUserProfiles();
        builder.ConfigureScrapbooks();
    }
}

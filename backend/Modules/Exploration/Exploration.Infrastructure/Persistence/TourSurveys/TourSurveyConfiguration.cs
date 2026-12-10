using Exploration.Domain.TourSurveys;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.TourSurveys;

internal static class TourSurveyConfiguration
{
    public static void ConfigureTourSurveys(this ModelBuilder modelBuilder)
    {
        ConfigureTourSurvey(modelBuilder.Entity<TourSurvey>());
    }

    private static void ConfigureTourSurvey(EntityTypeBuilder<TourSurvey> builder)
    {
        builder.Property(survey => survey.Name).HasMaxLength(200);
        builder.Property(survey => survey.Status).HasConversion<string>().HasMaxLength(20);

        builder.OwnsMany(survey => survey.Responses, responses =>
        {
            responses.ToJson();
            responses.Property(response => response.Id).ValueGeneratedNever();
            responses.Property(response => response.Transport).HasConversion<string>();
            responses.OwnsOne(response => response.Location);
        });
    }
}

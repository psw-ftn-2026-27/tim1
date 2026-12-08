using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;

namespace Shared.Infrastructure.Search;

public static class SearchModelBuilderExtensions
{
    /// <summary>
    /// Prepares a module's DbContext for smart search: turns on the two PostgreSQL extensions
    /// it needs (the module's next migration creates them if the database lacks them) and
    /// teaches EF how to write <see cref="SearchText.Normalize"/> as SQL.
    /// </summary>
    public static void UseSmartSearch(this ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("unaccent");
        modelBuilder.HasPostgresExtension("pg_trgm");

        modelBuilder.HasDbFunction(typeof(SearchText).GetMethod(nameof(SearchText.Normalize))!)
            .HasTranslation(arguments =>
            {
                var text = arguments[0];
                var lower = new SqlFunctionExpression(
                    "lower", [text], nullable: true, argumentsPropagateNullability: [true], typeof(string), text.TypeMapping);
                var unaccent = new SqlFunctionExpression(
                    "unaccent", [lower], nullable: true, argumentsPropagateNullability: [true], typeof(string), text.TypeMapping);
                return new SqlFunctionExpression(
                    "replace",
                    [
                        unaccent,
                        new SqlConstantExpression("dj", typeof(string), text.TypeMapping),
                        new SqlConstantExpression("d", typeof(string), text.TypeMapping)
                    ],
                    nullable: true,
                    argumentsPropagateNullability: [true, false, false],
                    typeof(string),
                    text.TypeMapping);
            });
    }
}

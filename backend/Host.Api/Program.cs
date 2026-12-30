using System.Text;
using System.Text.Json.Serialization;
using Exploration.Api;
using Exploration.Infrastructure;
using Games.Api;
using Games.Infrastructure;
using Hospitality.Api;
using Hospitality.Infrastructure;
using Host.Api;
using Identity.Api;
using Identity.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.IdentityModel.Tokens;
using Notifications.Api;
using Notifications.Infrastructure;
using Payment.Api;
using Payment.Infrastructure;
using Scalar.AspNetCore;
using Search.Api;
using Search.Infrastructure;
using Shared.Api;
using Shared.Infrastructure.Email;
using Shared.Infrastructure.Images;
using Social.Api;
using Social.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// One request body limit for the whole application: the largest image file plus headroom
// for the multipart envelope. An endpoint that needs a larger body raises it on itself with
// [RequestSizeLimit]. Kestrel enforces it while reading any body, including one sent
// without a Content-Length; the middleware below answers 413 before reading a body whose
// declared length is too large. See Shared/Shared.Infrastructure/Images/README.md.
const long maxRequestBodyBytes = ImageProcessor.MaxFileBytes + 4096;
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = maxRequestBodyBytes);

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .AddIdentityControllers()
    .AddExplorationControllers()
    .AddGamesControllers()
    .AddSocialControllers()
    .AddPaymentControllers()
    .AddNotificationsControllers()
    .AddSearchControllers()
    .AddHospitalityControllers();

// Live notifications. Enums travel as strings, the same as in the REST responses, so the
// frontend mirrors one shape of a notification. See Modules/Notifications/README.md.
builder.Services.AddSignalR()
    .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwt = builder.Configuration.GetSection("Jwt");
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!))
        };

        // A browser cannot send a header when it opens a WebSocket, so the notifications hub
        // takes the token from the access_token query parameter. Only on that path: everywhere
        // else a token in the URL would end up in logs and browser history.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken)
                    && context.HttpContext.Request.Path.StartsWithSegments("/hubs/notifications"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });
// A user whose email address is not confirmed may sign in and browse, but an action marked with
// [Authorize(Policy = AuthorizationPolicies.ConfirmedEmail)] refuses them with 403.
builder.Services.AddAuthorization(options => options.AddPolicy(
    AuthorizationPolicies.ConfirmedEmail,
    policy => policy.RequireClaim(AuthorizationPolicies.EmailVerifiedClaim, "true")));
// That 403 carries a title the frontend shows ("Potvrdite email adresu..."); every other
// authorization result keeps the framework's default response.
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ConfirmedEmailResultHandler>();

// Public forms are limited per network address; see [EnableRateLimiting] on the action.
builder.Services.AddPublicFormRateLimit(builder.Configuration);

// One mail queue for the whole application, sent in the background. See
// Shared/Shared.Infrastructure/Email/README.md.
builder.Services.AddEmail(builder.Configuration);

builder.Services
    .AddIdentityModule(builder.Configuration)
    .AddExplorationModule(builder.Configuration)
    .AddGamesModule(builder.Configuration)
    .AddSocialModule(builder.Configuration)
    .AddPaymentModule(builder.Configuration)
    .AddNotificationsModule(builder.Configuration)
    .AddSearchModule(builder.Configuration)
    .AddHospitalityModule(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.Use(async (context, next) =>
{
    var endpointLimit = context.GetEndpoint()?.Metadata.GetMetadata<IRequestSizeLimitMetadata>();
    var limit = endpointLimit is null ? maxRequestBodyBytes : endpointLimit.MaxRequestBodySize;
    if (context.Request.ContentLength > limit)
    {
        await Results.Problem(statusCode: StatusCodes.Status413PayloadTooLarge, title: "The request is too large.")
            .ExecuteAsync(context);
        return;
    }

    await next(context);
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.AddPreferredSecuritySchemes("Bearer"));
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationsHub>("/hubs/notifications");

app.Run();

public partial class Program;

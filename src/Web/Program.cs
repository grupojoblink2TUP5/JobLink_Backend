using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Application.Interfaces;
using Application.Services;
using Domain.Interfaces;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Web.Middlewares;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// CORS
var allowedOrigins = builder.Configuration["Cors:AllowedOrigins"]
    ?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    ?? [];

const string CorsPolicy = "FrontendCors";

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

// CONTROLLERS
builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var hasDateError = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .Any(entry =>
                    entry.Key.Contains("startDate", StringComparison.OrdinalIgnoreCase) ||
                    entry.Key.Contains("endDate", StringComparison.OrdinalIgnoreCase) ||
                    entry.Key.Contains("closingDate", StringComparison.OrdinalIgnoreCase) ||
                    entry.Value!.Errors.Any(error =>
                        error.ErrorMessage.Contains("DateTime", StringComparison.OrdinalIgnoreCase)));

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid request",
                Detail = hasDateError
                    ? "Ingresá una fecha correcta."
                    : "Los datos enviados no son válidos."
            };

            return new BadRequestObjectResult(problem);
        };
    });


// OPENAPI / SWAGGER 
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer(
        (document, context, cancellationToken) =>
        {
            var schemeName = "ApiBearerAuth";

            var securityScheme = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description =
                    "Paste the JWT token here."
            };

            document.Components ??= new OpenApiComponents();

            document.Components.SecuritySchemes
                ??= new Dictionary<string, IOpenApiSecurityScheme>();

            document.Components.SecuritySchemes[schemeName]
                = securityScheme;

            var schemeReference =
                new OpenApiSecuritySchemeReference(
                    schemeName,
                    document
                );

            var requirement =
                new OpenApiSecurityRequirement
                {
                    [schemeReference] = []
                };

            document.Security =
                new List<OpenApiSecurityRequirement>
                {
                    requirement
                };

            return Task.CompletedTask;
        });
});



// INYECCION DE DEPENDENCIAS 

// PASSWORD HASHER
builder.Services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();

//CLOUDINARY
builder.Services.AddHttpClient(
    "Cloudinary",
    client =>
    {
        var cloudName =
            builder.Configuration["CloudinarySettings:CloudName"];

        client.BaseAddress =
            new Uri(
                $"https://api.cloudinary.com/v1_1/{cloudName}/"
            );
    });

builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();

// AUTH
builder.Services.AddScoped<ICustomAuthenticationService, AuthenticationService>();

// EMAIL
builder.Services.AddScoped<IEmailService, EmailService>();


// COMPANY
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
builder.Services.AddScoped<ICompanyService, CompanyService>();

// APPLICATION
builder.Services.AddScoped<IApplicationRepository, ApplicationRepository>();
builder.Services.AddScoped<IApplicationService, ApplicationService>();

// APPLICATION HISTORY
builder.Services.AddScoped<IApplicationHistoryRepository, ApplicationHistoryRepository>();
builder.Services.AddScoped<IApplicationHistoryService, ApplicationHistoryService>();

// JOB OFFER
builder.Services.AddScoped<IJobOfferRepository, JobOfferRepository>();
builder.Services.AddScoped<IJobOfferService, JobOfferService>();

// USER
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();

// CV
builder.Services.AddScoped<ICvRepository, CvRepository>();
builder.Services.AddScoped<ICvService, CvService>();

// NOTIFICATION
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();

// EXPERIENCE
builder.Services.AddScoped<IExperienceRepository, ExperienceRepository>();
builder.Services.AddScoped<IExperienceService, ExperienceService>();

// EDUCATION
builder.Services.AddScoped<IEducationRepository, EducationRepository>();
builder.Services.AddScoped<IEducationService, EducationService>();

// MIDDLEWARE
builder.Services.AddTransient<GlobalExceptionHandlingMiddleware>();


// CONFIG DE LA BDD
builder.Services.AddDbContext<ApplicationContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SqlServerConnection"),
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 6,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null
            );
        }
    ));


// JWT AUTHENTICATION
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = builder.Configuration["Authentication:Issuer"],

                ValidAudience = builder.Configuration["Authentication:Audience"],

                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(
                        builder.Configuration["Authentication:SecretForKey"]!
                    )
                )
            };
    });



// APP


var app = builder.Build();


#region Apply EF Migrations

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();

    var dbContext = scope.ServiceProvider
        .GetRequiredService<ApplicationContext>();

    dbContext.Database.Migrate();
}


#endregion

// GLOBAL EXCEPTION MIDDLEWARE
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

// SWAGGER
//if (app.Environment.IsDevelopment())
//{
app.MapOpenApi();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint(
        "/openapi/v1.json",
        "JobLink API V1"
    );


});
//}

// PIPELINE
app.UseHttpsRedirection();

app.UseCors(CorsPolicy);

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();


// RUN
app.Run();
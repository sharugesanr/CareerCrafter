using CareerCrafter.AI.Infrastructure;
using CareerCrafter.API.Middlewares;
using CareerCrafter.Data;
using CareerCrafter.Repositories.Implementations;
using CareerCrafter.Repositories.Interfaces;
using CareerCrafter.Services.Implementations;
using CareerCrafter.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using System.Text;

namespace CareerCrafter.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // Bootstrap logger: active before configuration/DI exist, so startup failures
            // (bad connection string, missing secrets) are still logged. Replaces log4net.
            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .WriteTo.File(
                    path: "Logs/careercrafter-log-.txt",
                    rollingInterval: RollingInterval.Day,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext} - {Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            try
            {
                Log.Information("Starting CareerCrafter API");

                var builder = WebApplication.CreateBuilder(args);

                builder.Host.UseSerilog();

                builder.Services.AddDbContext<AppDbContext>(options =>
                    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

                builder.Services.AddScoped<IAuthRepository, AuthRepository>();
                builder.Services.AddScoped<IAuthService, AuthService>();

                builder.Services.AddScoped<IJobSeekerRepository, JobSeekerRepository>();
                builder.Services.AddScoped<IJobSeekerService, JobSeekerService>();


                builder.Services.AddScoped<IEmployerRepository, EmployerRepository>();
                builder.Services.AddScoped<IEmployerService, EmployerService>();

                builder.Services.AddScoped<IJobListingRepository, JobListingRepository>();
                builder.Services.AddScoped<IJobListingService, JobListingService>();


                builder.Services.AddScoped<IApplicationRepository, ApplicationRepository>();
                builder.Services.AddScoped<IApplicationService, ApplicationService>();

                builder.Services.AddScoped<IResumeRepository, ResumeRepository>();
                builder.Services.AddScoped<IResumeService, ResumeService>();


                builder.Services.AddScoped<IEmailService, EmailService>();
                builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
                builder.Services.AddScoped<INotificationService, NotificationService>();


                builder.Services.AddScoped<IAdminRepository, AdminRepository>();
                builder.Services.AddScoped<IAdminService, AdminService>();

                // Enterprise Architecture Refactor, Phase 3 — Organization & Platform Admin
                // backend: list/inspect every organization and drive its verify/reject/suspend/
                // reactivate workflow. Reuses INotificationService/IEmailService (already
                // registered above) for the non-blocking Organization Admin notifications each
                // action sends.
                builder.Services.AddScoped<IOrganizationRepository, OrganizationRepository>();
                builder.Services.AddScoped<IOrganizationService, OrganizationService>();

                // Enterprise Architecture Refactor, Phase 4 — Organization Admin backend: Employer
                // management, Department catalog, and the EmployeeOrganization request/review
                // workflow (OrganizationAdminController, InternalMobilityController). Phase 8 fix:
                // these two registrations were missing from Phase 4's original delivery — every
                // request to either controller would have failed at the DI-resolution step with
                // "Unable to resolve service for type ..." despite the app building cleanly, since
                // ASP.NET Core only resolves a controller's constructor dependencies per-request,
                // not at startup.
                builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
                builder.Services.AddScoped<IDepartmentService, DepartmentService>();
                builder.Services.AddScoped<IEmployeeOrganizationRepository, EmployeeOrganizationRepository>();
                builder.Services.AddScoped<IEmployeeOrganizationService, EmployeeOrganizationService>();

                // Phase 3 — AI Infrastructure: Groq chat completion client (Polly retry +
                // circuit breaker), provider-agnostic embeddings client (HuggingFace today, via
                // EmbeddingProviderFactory), prompt template registry, response cache. No
                // feature yet calls these (Phase 4+ does) — this just wires the plumbing in.
                builder.Services.AddAIInfrastructure(builder.Configuration);

                // Phase 4 — AI Resume Understanding + Skill Profiling: resume text extraction
                // (PdfPig/OpenXml), Groq-backed structured parsing, deterministic taxonomy
                // normalization, and the candidate-facing skill profile CRUD service.
                builder.Services.AddScoped<ISkillTaxonomyRepository, SkillTaxonomyRepository>();
                builder.Services.AddScoped<ISkillProfileRepository, SkillProfileRepository>();
                builder.Services.AddScoped<IResumeTextExtractorService, ResumeTextExtractorService>();
                builder.Services.AddScoped<ISkillNormalizationService, SkillNormalizationService>();
                builder.Services.AddScoped<ISkillEmbeddingService, SkillEmbeddingService>();
                builder.Services.AddScoped<ISkillProfileService, SkillProfileService>();
                builder.Services.AddScoped<IResumeParsingService, ResumeParsingService>();

                // Phase 5 — Matching + Explainability: embedding generation for listings/skills,
                // quantitative match scoring (semantic + keyword + location blend), LLM-backed
                // explanations with a deterministic fallback, and the orchestration/persistence
                // layer everything else (recommendations, apply-time scoring, explain-a-match) calls into.
                builder.Services.AddScoped<IMatchResultRepository, MatchResultRepository>();
                builder.Services.AddScoped<IJobEmbeddingService, JobEmbeddingService>();
                builder.Services.AddScoped<IMatchingService, MatchingService>();
                builder.Services.AddScoped<IExplainabilityService, ExplainabilityService>();
                builder.Services.AddScoped<IMatchResultService, MatchResultService>();

                // Enterprise Architecture Refactor, Phase 9 — on-demand per-resume match scoring
                // (JobListingController's GET {id}/resume-matches) reuses IMatchingService above
                // plus the Phase 4 resume text-extraction/parsing services already registered
                // below; no new AI provider wiring needed.
                builder.Services.AddScoped<IResumeMatchService, ResumeMatchService>();

                // Phase 7 — Internal Mobility, Learning Recommendations, Career Advisor. Internal
                // Mobility (T53-T54) reuses IJobListingRepository/IMatchResultService above — no
                // new registrations needed for it. Learning Recommendations (T55-T57) resolves a
                // candidate's skill gap (via IMatchingService, wrapped by ISkillGapService) into
                // catalog resources with an AI-written rationale. Career Advisor (T58-T59) is a
                // single-session-per-candidate chat backed by ChatSession/ChatMessage.
                builder.Services.AddScoped<ISkillGapService, SkillGapService>();
                builder.Services.AddScoped<ILearningResourceRepository, LearningResourceRepository>();
                builder.Services.AddScoped<ILearningRecommendationRepository, LearningRecommendationRepository>();
                builder.Services.AddScoped<ILearningRecommendationService, LearningRecommendationService>();
                builder.Services.AddScoped<IChatRepository, ChatRepository>();
                builder.Services.AddScoped<ICareerAdvisorService, CareerAdvisorService>();

                // File storage: "Local" (default, wwwroot/resumes, current behavior unchanged) or
                // "AzureBlob" (set FileStorage:Provider + FileStorage:AzureBlob:ConnectionString once
                // a Storage Account exists). ResumeService/AdminService depend only on
                // IFileStorageService, so switching providers here is the only change needed.
                var fileStorageProvider = builder.Configuration["FileStorage:Provider"] ?? "Local";
                if (string.Equals(fileStorageProvider, "AzureBlob", StringComparison.OrdinalIgnoreCase))
                {
                    builder.Services.AddSingleton<IFileStorageService, AzureBlobFileStorageService>();
                }
                else
                {
                    builder.Services.AddSingleton<IFileStorageService, LocalFileStorageService>();
                }

                var jwtSettings = builder.Configuration.GetSection("JwtSettings");
                var secretKey = jwtSettings["SecretKey"];
                if (string.IsNullOrWhiteSpace(secretKey))
                {
                    throw new InvalidOperationException(
                        "JwtSettings:SecretKey is not configured. Set it via 'dotnet user-secrets' locally " +
                        "or Azure App Service Configuration / Key Vault in production " +
                        "(see SECURITY-CONFIGURATION.md).");
                }

                builder.Services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings["Issuer"],
                        ValidAudience = jwtSettings["Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
                    };
                });



                // Controllers
                builder.Services.AddControllers();

                builder.Services.AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = new Asp.Versioning.ApiVersion(1, 0);
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.ReportApiVersions = true;
                })
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                });

                // Swagger
                builder.Services.AddEndpointsApiExplorer();
                builder.Services.AddSwaggerGen(c =>
                {
                    c.SwaggerDoc("v1", new OpenApiInfo { Title = "CareerCrafter API", Version = "v1" });
                    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        Description = "Enter: Bearer {your token}",
                        Name = "Authorization",
                        In = ParameterLocation.Header,
                        Type = SecuritySchemeType.ApiKey,
                        Scheme = "Bearer"
                    });
                    c.AddSecurityRequirement(new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "Bearer"
                                }
                            },
                            Array.Empty<string>()
                        }
                    });
                });

                // CORS — allowed origins are configuration-driven so a new Azure frontend URL
                // is an appsettings/App Service Configuration change, not a code change.
                var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
                if (allowedOrigins == null || allowedOrigins.Length == 0)
                {
                    allowedOrigins = new[] { "http://localhost:5173" };
                }

                builder.Services.AddCors(options =>
                {
                    options.AddPolicy("AllowReactApp", policy =>
                    {
                        policy.WithOrigins(allowedOrigins)
                              .AllowAnyHeader()
                              .AllowAnyMethod();
                    });
                });

                // Health checks for Azure App Service (liveness/readiness probing).
                builder.Services.AddHealthChecks()
                    .AddDbContextCheck<AppDbContext>("database");

                var app = builder.Build();


                if (app.Environment.IsDevelopment())
                {
                    app.UseSwagger();
                    app.UseSwaggerUI();
                }
                app.UseMiddleware<ExceptionMiddleware>();
                app.UseStaticFiles();

                app.UseHttpsRedirection();
                app.UseCors("AllowReactApp");

                app.UseAuthentication();
                app.UseAuthorization();
                app.MapControllers();
                app.MapHealthChecks("/health");

                app.Run();
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "CareerCrafter API terminated unexpectedly");
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }
    }
}

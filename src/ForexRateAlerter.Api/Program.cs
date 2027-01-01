using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Serilog;
using ForexRateAlerter.Core.Interfaces;
using ForexRateAlerter.Core.Models;
using ForexRateAlerter.Infrastructure.Data;
using ForexRateAlerter.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container.
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register HttpClient
builder.Services.AddHttpClient();
builder.Services.AddHttpClient("FxRatesApi", (serviceProvider, client) =>
{
    var configuration = serviceProvider.GetRequiredService<IConfiguration>();
    var baseUrl = configuration["fxapi:BaseUrl"];
    
    if (string.IsNullOrWhiteSpace(baseUrl))
    {
        throw new InvalidOperationException(
            "Configuration value 'fxapi:BaseUrl' is required but was not found or is empty.");
    }
    
    if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri))
    {
        throw new InvalidOperationException(
            $"Configuration value 'fxapi:BaseUrl' must be a valid absolute URI. Received: '{baseUrl}'");
    }
    
    client.BaseAddress = uri;
});

// Configure Settings
builder.Services.Configure<ForexRateAlerter.Core.Models.ExternalApiSettings>(
    builder.Configuration.GetSection("fxapi"));

// Register application services
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IExchangeRateService, ExchangeRateService>();
builder.Services.AddScoped<IAlertService, AlertService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IExchangeRateHistoryService, ExchangeRateHistoryService>();

// Register background services
// Alert monitoring (every hour)
builder.Services.AddHostedService<AlertBackgroundService>();

// Synthetic rate calculation via triangular arbitrage (every hour)
builder.Services.AddHostedService<ExchangeRateSyncService>();

// External API baseline fetch from exchangerate-api.com (every 24 hours)
builder.Services.AddHostedService<ExternalRateFetchService>();

// Configure JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
        options.Events = new JwtBearerEvents
        {
            // Tokens last 7 days, so check that the account is still active and has the same role and password
            OnTokenValidated = async context =>
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                var role = context.Principal!.FindFirstValue(ClaimTypes.Role);
                var passwordHash = int.TryParse(context.Principal!.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                    && Enum.TryParse<UserRole>(role, out var tokenRole)
                        ? await db.Users.Where(u => u.Id == id && u.IsActive && u.Role == tokenRole)
                            .Select(u => u.PasswordHash).FirstOrDefaultAsync()
                        : null;
                var isCurrent = passwordHash != null && PasswordTokens.Matches(
                    context.Principal!.FindFirstValue(PasswordTokens.SessionClaim),
                    PasswordTokens.SessionStamp(passwordHash, builder.Configuration["Jwt:Key"]!));

                if (!isCurrent)
                {
                    context.Fail("The account was deactivated or changed.");
                }
            }
        };
    });

builder.Services.AddAuthorization();

// Slow down password guessing and bulk sign-ups
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Too many attempts. Please wait a minute and try again." }, token);
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Configure Swagger/OpenAPI
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo 
    { 
        Title = "Forex Rate Alerter API", 
        Version = "v1",
        Description = "A comprehensive Forex Rate Alerting system with real-time notifications",
        Contact = new OpenApiContact
        {
            Name = "Hope Kali",
            Email = "hopekali.devspace@gmail.com"
        }
    });

    // Add JWT Authentication to Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme (Example: 'Bearer 12345abcdef')",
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

    // Include XML comments
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
    }
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultPolicy", policy =>
    {
        policy.WithOrigins(
            "http://localhost:3000", 
            "https://localhost:3001",
            "http://localhost:5173"  // Vue app URL
        )
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Forex Rate Alerter API v1");
    });
}
else
{
    // For production, serve the Vue app
    app.UseDefaultFiles();
    app.UseStaticFiles();

    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Forex Rate Alerter API v1");
    });
}

// app.UseHttpsRedirection();
app.UseCors("DefaultPolicy");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Ensure database is created and migrated
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if(context.Database.IsRelational())
    {
        context.Database.Migrate();
    }
}
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }
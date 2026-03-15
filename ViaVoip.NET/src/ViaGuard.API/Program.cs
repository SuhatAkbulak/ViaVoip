using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ViaGuard.API.Auth;
using ViaGuard.Core;
using ViaGuard.Core.Interfaces;
using ViaGuard.Infrastructure;
using ViaGuard.Infrastructure.Clients;
using ViaGuard.Infrastructure.Data;
using ViaGuard.Services;

var builder = WebApplication.CreateBuilder(args);

// Config
builder.Services.Configure<ViaGuardOptions>(builder.Configuration.GetSection(ViaGuardOptions.SectionName));
builder.Services.Configure<FrontendOptions>(builder.Configuration.GetSection(FrontendOptions.SectionName));

// Tek authentication scheme: JWT (Bearer) veya X-API-Key — tek handler, iki yol
var frontend = builder.Configuration.GetSection(FrontendOptions.SectionName).Get<FrontendOptions>();
var key = Encoding.UTF8.GetBytes(frontend?.JwtSecret ?? "ViaGuard-Frontend-ChangeInProduction-Min32Chars!!");
var tokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuerSigningKey = true,
    IssuerSigningKey = new SymmetricSecurityKey(key),
    ValidateIssuer = true,
    ValidIssuer = "ViaVoip",
    ValidateAudience = true,
    ValidAudience = "ViaVoip.Frontend",
    ValidateLifetime = true,
    ClockSkew = TimeSpan.Zero
};
builder.Services.AddAuthentication(ViaGuardAuthOptions.DefaultSchemeName)
    .AddScheme<ViaGuardAuthOptions, ViaGuardAuthHandler>(ViaGuardAuthOptions.DefaultSchemeName, options =>
    {
        options.TokenValidationParameters = tokenValidationParameters;
        options.ApiKeyHeaderName = "X-API-Key";
    });
builder.Services.AddAuthorization();

// CORS
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
{
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
}));

// N-tier: Infrastructure (Data Access + external clients) + Services (Business Logic)
builder.Services.AddViaGuardInfrastructure(builder.Configuration);
builder.Services.AddHttpClient<IWeaviateClient, WeaviateClient>();
builder.Services.AddViaGuardServices();

// AMI (AJAM) client — Infrastructure.AddViaGuardInfrastructure içinde de kayıtlı
builder.Services.AddScoped<IAsteriskAjamClient, AsteriskAjamClient>();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase);

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ViaGuard API",
        Version = "v1",
        Description = "ViaVoip — Public API surface"
    });

    o.DocInclusionPredicate((docName, apiDesc) =>
    {
        var controller = apiDesc.ActionDescriptor.RouteValues.TryGetValue("controller", out var c)
            ? c
            : null;

        // Sadece son kullanıcıya verilecek dashboard API'leri:
        // - VirtualPBX (santral ekleme/çıkarma/düzenleme/test)
        // - Calls (masked), PlannedCall
        // - Agi (AGI port durumu)
        if (string.Equals(controller, "VirtualPBX", StringComparison.OrdinalIgnoreCase))
            return true;
        if (string.Equals(controller, "Calls", StringComparison.OrdinalIgnoreCase))
            return true;
        if (string.Equals(controller, "PlannedCall", StringComparison.OrdinalIgnoreCase))
            return true;
        if (string.Equals(controller, "Agi", StringComparison.OrdinalIgnoreCase))
            return true;

        // Diğer her şeyi Swagger dışı bırak (Auth, ProjectSettings, root, health vb.)
        return false;
    });

    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Description = "JWT: Bearer {token}"
    });
    o.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Name = "X-API-Key",
        Type = SecuritySchemeType.ApiKey,
        Description = "Public API: Santral bazlı API Key (JWT yerine kullanılabilir)"
    });
    // İkisi de opsiyonel; biri yeterli (Bearer veya ApiKey)
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        },
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "ApiKey" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Veritabanı bağlantısını başlangıçta test et ve logla
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ViaGuardDbContext>();
    try
    {
        if (db.Database.CanConnect())
        {
            app.Logger.LogInformation("Database: connected (SQL Server)");
            try
            {
                db.Database.Migrate();
                app.Logger.LogInformation("Database: migrations applied");
            }
            catch (Exception ex)
            {
                app.Logger.LogError(ex, "Database: migration failed");
            }
        }
        else
            app.Logger.LogWarning("Database: CanConnect returned false");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Database: connection failed");
    }
}

// 1) OPTIONS preflight — ilk middleware, kesin CORS başlığı
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Method == "OPTIONS")
    {
        ctx.Response.Headers["Access-Control-Allow-Origin"] = "*";
        ctx.Response.Headers["Access-Control-Allow-Methods"] = "GET, POST, PUT, PATCH, DELETE, OPTIONS";
        ctx.Response.Headers["Access-Control-Allow-Headers"] = "Content-Type, Authorization, X-API-Key";
        ctx.Response.StatusCode = 204;
        return;
    }
    await next();
});

app.Use(async (context, next) =>
{
    context.Request.EnableBuffering();
    await next();
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => { c.SwaggerEndpoint("/swagger/v1/swagger.json", "ViaGuard API v1"); });
}

app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    name = "ViaVoip API",
    description = "Backend — Geo + Masking, STT, Weaviate, BiGaraj",
    endpoints = new[] { "/health", "/api/auth/login", "/api/projectsettings" }
}));
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

app.Run();

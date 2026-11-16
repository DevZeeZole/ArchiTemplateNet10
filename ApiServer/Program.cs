using ApiServer.Auth;
using ApiServer.Common;
using ApiServer.Middleware;
using ApiServer.NetworkSecurity;
using ApiServer.Profiles;
using ApiServer.StartupConfig;
using Application.Profiles;
using Infrastructure.Data.DbContexts;
using Infrastructure.Data.Entities;
using Infrastructure.Profiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Secrets come from User Secrets (Development) or environment variables; stop early if any are missing.
RequiredConfigurationValidator.Validate(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // "Authorize" button in Swagger UI: paste a JWT issued by JwtService.GenerateToken
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Name = "Authorization"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnectionV2");

// use for migration
builder.Services.AddDbContext<CodeFirstDbContext>(options =>
{
    options.UseSqlServer(connectionString);
}, ServiceLifetime.Scoped);

// use for transaction
builder.Services.AddDbContext<DbFirstDbContext>(options =>
{
    options.UseSqlServer(connectionString);
}, ServiceLifetime.Scoped);

builder.Services.AddHttpContextAccessor();
builder.Services.AddProjectServices();
builder.Services.AddJwtConfiguration(builder.Configuration);

builder.Services.AddAutoMapper(cfg =>
{
    cfg.AddProfile<DefaultMapperProfile>();
    cfg.AddProfile<DtoModelMapperProfile>();
    cfg.AddProfile<EntityModelMapperProfile>();
});

builder.Services.AddCorsConfiguration(builder.Configuration);
builder.Services.AddNetworkSecurity(builder.Configuration);

builder.Services.AddHostedService<InitializationService>();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(CorsConfig.PolicyName);   // first, so a NetworkSecurity 400 refusal still carries CORS headers
app.UseNetworkSecurity();             // decrypts {"request"} bodies, encrypts JSON responses (NetworkSecurity.md)

app.UseMiddleware<RequestCorrelationMiddleware>();
app.UseMiddleware<AppLoggingContextMiddleware>();

app.UseAuthentication();           // <-- Must be **before** RequestLoggingMiddleware
app.UseAuthorization();

app.UseMiddleware<RequestLoggingMiddleware>(); // Now context.User is populated
app.UseMiddleware<TokenValidationMiddleware>(); // checks token for protected routes

app.MapControllers();

app.Run();

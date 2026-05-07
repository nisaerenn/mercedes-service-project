using System.Security.Claims;
using System.Text;
using BlackHat.Vrs.Application;
using BlackHat.Vrs.Api;
using BlackHat.Vrs.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// API projesinin DbContext, servis, repository ve JWT ayarlarını DI container'a kaydeder.
// Controllerlar iş mantığına bu servis kayıtları üzerinden erişir.
builder.Services.AddVrsInfrastructure(builder.Configuration);
// API controllerlarını ve model validation hata formatını yapılandırır.
// Geçersiz requestlerde standart ApiErrorResponse dönmesini sağlar.
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).ToList();
            return new BadRequestObjectResult(new ApiErrorResponse(false, "Dogrulama hatasi.", errors));
        };
    });

var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
// JWT Bearer authentication ayarlarını appsettings içindeki issuer, audience ve signing key ile kurar.
// [Authorize] attribute kullanan API endpointleri bu doğrulama üzerinden korunur.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            RoleClaimType = ClaimTypes.Role,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
// Swagger/OpenAPI dokümantasyonunu ve Bearer token güvenlik şemasını ekler.
// Geliştirme ortamında API testlerini kolaylaştırmak için kullanılır.
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Mercedes-Benz Yetkili Servis Yonetim Sistemi API",
        Version = "v1"
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT kullanimi: Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// API exception middleware'i tüm controller hatalarını standart JSON response'a çevirir.
// Pipeline'ın başında çalışarak kontrollü uygulama hatalarını yakalar.
app.UseMiddleware<ApiExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    // Geliştirme ortamında migrationları uygular ve demo veriyi hazırlar.
    // Swagger UI da yalnızca development ortamında açılır.
    await app.Services.InitializeVrsDatabaseAsync();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
// Attribute routing kullanan API controllerlarını endpoint pipeline'a bağlar.
// /api/... route'ları bu çağrıdan sonra aktif olur.
app.MapControllers();
app.Run();

using System.Text;
using EImza.Api.Auth;
using EImza.Api.Data;
using EImza.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Servisler — ilk-giriş parola değişimi tüm yetkili uçlarda zorlanır.
builder.Services.AddControllers(options =>
    options.Filters.Add<PasswordChangeGuardFilter>());
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Veritabanı: PostgreSQL + snake_case tablo/sütun isimlendirmesi
builder.Services.AddDbContext<EImzaDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Default"))
       .UseSnakeCaseNamingConvention());

// Uygulama servisleri
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<LoginThrottle>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<IActivityLogger, ActivityLogger>();

// Günlük veritabanı yedeği (pg_dump) — ayarlar: appsettings.json "Backup"
builder.Services.AddHostedService<BackupService>();

// Kimlik doğrulama (JWT — yalnızca admin uçları için)
var jwt = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
        };
    });
builder.Services.AddAuthorization();

// CORS — web frontend'in erişebilmesi için (üretimde sadece web domain'ine daraltılır)
const string WebCorsPolicy = "web";
builder.Services.AddCors(options =>
{
    options.AddPolicy(WebCorsPolicy, policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    // HTTPS yönlendirmesi yalnızca üretimde (yerel LAN demosu düz HTTP üzerinden çalışır)
    app.UseHttpsRedirection();
}

app.UseCors(WebCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Açılışta migration + başlangıç süper admin seed'i (PostgreSQL erişilebilir olmalı)
await DbSeeder.SeedAsync(app.Services);

app.Run();

// Entegrasyon testlerinin (WebApplicationFactory) erişebilmesi için.
public partial class Program;

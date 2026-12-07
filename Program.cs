using Game_backend_Thithu2.Data;
using Game_backend_Thithu2.Middlewares;
using Game_backend_Thithu2.Security;
using Game_backend_Thithu2.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Controllers & Custom validation error response
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var firstError = context.ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(msg => !string.IsNullOrWhiteSpace(msg)) ?? "Dữ liệu gửi lên không hợp lệ";

            return new BadRequestObjectResult(new { message = firstError });
        };
    });

// Database Connection
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Thiếu cấu hình ConnectionStrings:DefaultConnection. Hãy khai báo trong appsettings.Development.json hoặc biến môi trường ConnectionStrings__DefaultConnection.");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString));
});

// Services & Security
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<GuildService>();
builder.Services.AddScoped<AdminService>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = "JwtCookie";
        options.DefaultChallengeScheme = "JwtCookie";
        options.DefaultForbidScheme = "JwtCookie";
    })
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, NoopAuthHandler>("JwtCookie", null);

builder.Services.AddAuthorization();

// Swagger Configuration
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "GAM106 - Guild Management Web API",
        Version = "v1",
        Description = "API Quản lý Bang hội Game Online cho Đề thi thử 2"
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Nhập Token theo dạng 'Bearer {token}' để test khi không dùng HttpOnly Cookie",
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

var app = builder.Build();

// Seed database on startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var db = services.GetRequiredService<AppDbContext>();
        await DbInitializer.SeedAsync(db);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Lỗi xảy ra khi khởi tạo CSDL / Migration / Seed data");
    }
}

// Exception & Status code handling middleware
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseStatusCodePages(async ctx =>
{
    var res = ctx.HttpContext.Response;
    if (res.StatusCode == StatusCodes.Status401Unauthorized && !res.HasStarted)
    {
        res.ContentType = "application/json; charset=utf-8";
        await res.WriteAsJsonAsync(new { message = "Bạn cần đăng nhập để thực hiện chức năng này" });
    }
    else if (res.StatusCode == StatusCodes.Status403Forbidden && !res.HasStarted)
    {
        res.ContentType = "application/json; charset=utf-8";
        await res.WriteAsJsonAsync(new { message = "Bạn không có quyền thực hiện chức năng này" });
    }
});

// Enable Swagger UI
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "GAM106 Web API v1");
    c.RoutePrefix = "swagger";
});

// Auth & Routing
app.UseMiddleware<RealtimeAuthMiddleware>();
app.UseAuthorization();

app.MapControllers();

app.Run();

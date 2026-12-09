using Application.Modules.Admin.Interfaces;
using Application.Modules.Identity.Interfaces;
using FluentValidation;
using FluentValidation.AspNetCore;
using GlobalConnect.Application.Modules.Identity.DTOs;
using GlobalConnect.Application.Modules.Provider.Interfaces;
using GlobalConnect.Application.Modules.Appointments.Interfaces;
using GlobalConnect.Domain.Models;
using GlobalConnect.Infrastructure.Data;
using GlobalConnect.Infrastructure.Services;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException("Jwt:Key must be set (at least 32 characters) through user secrets or environment variables.");
var issuer = builder.Configuration["Jwt:Issuer"] ?? "GlobalConnectAPI";
var audience = builder.Configuration["Jwt:Audience"] ?? "GlobalConnectClient";


// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<IProviderService, ProviderService>();
// Add Services
builder.Services.AddScoped<IAdminService , AdminService>();
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IGoogleCalendarService, GoogleCalendarService>();
builder.Services.AddHostedService<TelegramBotService>();
builder.Services.AddDataProtection().SetApplicationName("GlobalConnect");

// Configure Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
    });

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequest>(); // Finds all validators

//builder.Services.AddDbContext<GlobalConnectDbContext>(options =>
//{
//    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
//    //options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnectionLocal"));
//});
builder.Services.AddDbContext<GlobalConnectDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddCors(options =>
{
    options.AddPolicy("GlobalConnectFrontend", policy =>
    {
        policy.WithOrigins(
            "https://localhost:7230",
            "http://localhost:5288"
            )
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // Important for Auth;

    });
});

var app = builder.Build();

app.UseCors("GlobalConnectFrontend");

// Configure the HTTP request pipeline.
// Swagger exposes every endpoint, so it is only served while developing.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}


app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();


// SEED DATA
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<GlobalConnectDbContext>();
    // Auto-migrate (creates .db file if not exists)
    context.Database.Migrate();

    // Demo accounts all share the password "password123", so they are only seeded while developing.
    if (app.Environment.IsDevelopment() && !context.Users.Any())
    {
        // Password: "password123" (Hashed with BCrypt)
        string defaultHash = BCrypt.Net.BCrypt.HashPassword("password123");

        var providers = new List<User>
        {
            // 1. Admin User
            new User {
                Name = "Admin",
                Email = "admin@example.com",
                MobileNumber = "0000",
                PasswordHash = defaultHash,
                Role = UserRoles.Admin,
                Nationality = "Saudi Arabia",
                IsActive = true,
                PhotoUrl = "https://randomuser.me/api/portraits/women/44.jpg"

            },

            // 2. Active Provider (Cardiologist)
            new User {
                Name = "Dr. Ahmed Ali",
                Email = "Ahmed@example.com",
                MobileNumber = "01012345678",
                PasswordHash = defaultHash,
                Role = UserRoles.Provider,
                Specialty = "Cardiologist",
                Bio = "Senior consultant with 15 years experience in interventional cardiology.",
                Nationality = "Egypt",
                GoogleBookingUrl = "https://calendar.google.com",
                IsActive = true,
                PhotoUrl = "https://randomuser.me/api/portraits/men/32.jpg"
            },

            // 3. Active Provider (Dermatologist)
            new User {
                Name = "Dr. Sara Hassan",
                Email = "Sara@example.com",
                MobileNumber = "01112345678",
                PasswordHash = defaultHash,
                Role = UserRoles.Provider,
                Specialty = "Dermatologist",
                Bio = "Specialist in cosmetic dermatology and laser treatments.",
                Nationality = "Egypt",
                GoogleBookingUrl = "https://calendar.google.com",
                IsActive = true,
                PhotoUrl = "https://randomuser.me/api/portraits/women/44.jpg"
            },

             // 4. Active Provider (Psychiatrist)
            new User {
                Name = "Dr. Omar Khaled",
                Email = "omar@example.com",
                MobileNumber = "01212345678",
                PasswordHash = defaultHash,
                Role = UserRoles.Provider,
                Specialty = "Psychiatrist",
                Bio = "Helping you achieve mental wellness and balance.",
                Nationality = "Saudi Arabia",
                GoogleBookingUrl = "https://calendar.google.com",
                IsActive = true,
                PhotoUrl = "https://randomuser.me/api/portraits/men/85.jpg"
            },

            // 5. Pending Provider (Inactive - won't show on Home, shows in Admin)
            new User {
                Name = "Dr. New User",
                Email = "newuser@exmaple.com",
                MobileNumber = "01512345678",
                PasswordHash = defaultHash,
                Role = UserRoles.Provider,
                Specialty = "General Practitioner",
                Nationality = "Saudi Arabia",
                IsActive = false, // <--- Pending Admin Approval
                PhotoUrl = "",
            }
        };

        context.Users.AddRange(providers);
        context.SaveChanges();
    }
}


app.Run();

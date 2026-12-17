using BlindSystem.Domain.Entities;
using BlindSystem.Domain.Interfaces;
using BlindSystem.Domain.Service_Contract;
using BlindSystem.Domain.Service_Contract.MedicalProfileInterface;
using BlindSystem.Infrastructure;
using BlindSystem.Infrastructure.Data.DBContext;
using BlindSystem.Infrastructure.Repositories;
using BlindSystem.Service.AuthenSystem;
using BlindSystem.Service.Interfaces;
using BlindSystem.Service.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Smart_Blind_System.API.MailService;
using Smart_Blind_System.API.Mapping;
using System.Text;
using Smart_Blind_System.API.DTOs.IdentityUser;


namespace Smart_Blind_System
{
    public class Program
    {
        public static void Main(string[] args)
        {

            var builder = WebApplication.CreateBuilder(args);
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
            builder.WebHost.UseUrls($"http://*:{port}");
            builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

            // Add services to the container.

            builder.Services.AddControllers();
            builder.Services.AddCors(options => options.AddPolicy("SimulatorWeb", policy =>
                policy.WithOrigins("http://localhost:5500")
                    .WithHeaders("Content-Type", "Authorization")
                    .WithMethods("GET", "POST", "DELETE")));
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped(typeof(IAuth), typeof(Auth));

            builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            builder.Services.AddTransient<IMailService, MailService>();
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<IMedicalProfileService, MedicalProfileService>();
            builder.Services.AddScoped<IAlertService, AlertService>();
            builder.Services.AddAutoMapper(_ => { }, typeof(MedicalMappingProfile));
            builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>()
      .AddEntityFrameworkStores<BlindSystemDbContext>()
      .AddDefaultTokenProviders();


            _ = JwtTokenLifetime.GetExpirationDate(builder.Configuration["JWT:DurationInDays"]);

            //Add JWT Setting
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;

                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters()
                {
                    ValidateIssuer = true,
                    ValidIssuer = builder.Configuration["JWT:Issuer"],

                    ValidateAudience = true,
                    ValidAudience = builder.Configuration["JWT:ValidAudience"],



                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JWT:key"])),


                    RequireExpirationTime = true,
                    ValidateLifetime = true,
                    RequireSignedTokens = true,
                };

            })
            .AddGoogle(options =>
                 {
                     options.ClientId = builder.Configuration["Google:ClientId"];
                     options.ClientSecret = builder.Configuration["Google:ClientSecret"];


                 });


            builder.Services.Configure<IdentityOptions>(options =>
            {
                options.Password.RequiredLength = PasswordPolicy.MinimumLength;
                options.Password.RequireUppercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireNonAlphanumeric = true;

                options.Tokens.PasswordResetTokenProvider = TokenOptions.DefaultEmailProvider;
            });
            //Login With Google



            #region Configration DateBase
            //Default DataBase
            builder.Services.AddDbContext<BlindSystemDbContext>(options =>
        {

            options.UseSqlServer(
                builder.Configuration.GetConnectionString("DefaultConnection"),
                sqlOptions => sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null
                )
            );
        });

            builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
            {
                options.TokenLifespan = TimeSpan.FromHours(1);
            });

            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "Smart_Blind_System.API", Version = "v1" });

                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter 'Bearer' [space] and then your valid token."
                });


                options.AddSecurityRequirement(new OpenApiSecurityRequirement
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
            new string[] {}
        }
    });
            });

            #endregion
            var app = builder.Build();

            #region Configure_MiddelWare


            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
                options.RoutePrefix = string.Empty;
            });

            //app.UseHttpsRedirection();
            if (app.Environment.IsDevelopment())
            {
                app.UseCors("SimulatorWeb");
            }
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseExceptionHandler(errorApp =>
            {
                errorApp.Run(async context =>
                {
                    var exception = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
                    context.Response.ContentType = "application/json";
                    context.Response.StatusCode = 500;
                    await context.Response.WriteAsJsonAsync(new
                    {
                        Error = exception?.Error?.Message,
                        Detail = exception?.Error?.InnerException?.Message,
                        StackTrace = exception?.Error?.StackTrace
                    });
                });
            });

            #endregion

            app.MapControllers();

            app.Run();
        }
    }
}

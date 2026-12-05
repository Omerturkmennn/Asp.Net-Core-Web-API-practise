using Microsoft.EntityFrameworkCore;
using Repositories.Contracts;
using Repositories.EFcore;
using Services.Contracts;
using Services;
using Entities1.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;
using Presentation.ActionFilters;
using Microsoft.AspNetCore.Mvc.Versioning;
using Presentation.Controllers;
using Marvin.Cache.Headers;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Identity;
using Entities1.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace WebApplication3.Extensions
{
    public static class ServicesExtensions
    {
       
        public static void ConfigureSqlContext(this IServiceCollection services, IConfiguration configuration)
        {
            
            services.AddDbContext<RepositoryContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("sqlConnection")));
        }

       
        public static void ConfigureRepositoryManager(this IServiceCollection services) =>
          
            services.AddScoped<IRepositoryManager, RepositoryManager>();



        public static void ConfigureServiceManager(this IServiceCollection services)
        {
            services.AddScoped<IServiceManager, ServiceManager>();
        }

       
        public static void ConfigureLoggerService(this IServiceCollection services) 
        { 
            services.AddSingleton<ILoggerService,LoggerManager>();
        }

        public static void ConfigureActionFilters(this IServiceCollection services)
        {
            services.AddScoped<ValidationFilterAttribute>();
            services.AddScoped<LogFilterAttributes>();
            services.AddScoped<ValidateMediatypeAttribute>();
            services.AddScoped<InvalidateCacheAttribute>();
        }

        public static void ConfigureCors(this IServiceCollection services) 
        {
            services.AddCors(options =>
            {
                options.AddPolicy("CorsPolicy",builder =>  
                builder.AllowAnyOrigin()
                .AllowAnyMethod()
                .AllowAnyHeader()
                .WithExposedHeaders("X-Pagination")
                );

            });
        }

        public static void ConfigureDataShaper(this IServiceCollection services) 
        {
            services.AddScoped<IDataShaper<BookDto>, DataShaper<BookDto>>(); 
        }


        public static void AddCustomMediaTypes(this IServiceCollection services)
        {
            services.Configure<MvcOptions>(config =>
            {
               
                var systemTextJsonOutputFormatter = config
                    .OutputFormatters
                    .OfType<SystemTextJsonOutputFormatter>()?.FirstOrDefault(); 

                if (systemTextJsonOutputFormatter is not null)
                {
                    
                    systemTextJsonOutputFormatter.SupportedMediaTypes
                        .Add("application/vnd.omerturkmen.hateoas+json");
                }

                var xmlOutputFormatter= config
                .OutputFormatters
                .OfType<XmlDataContractSerializerOutputFormatter>()?.FirstOrDefault();

                if(xmlOutputFormatter is not null)
                {
                    xmlOutputFormatter.SupportedMediaTypes
                    .Add("application/vnd.omerturkmen.hateoas+json");
                }
            });
        }

        public static void ConfigureVersioning(this IServiceCollection services)
        {
            services.AddApiVersioning(options =>
            {
                options.ReportApiVersions=true; 
                options.AssumeDefaultVersionWhenUnspecified=true;
                options.DefaultApiVersion = new ApiVersion(1, 0);
                options.ApiVersionReader = new HeaderApiVersionReader("api-version");
                
            });
        }

        public static void ConfigureResponseCaching(this IServiceCollection services)
        {
            services.AddResponseCaching();
        }

        public static void ConfigureHttpCacheHeaders(this IServiceCollection services)
        {
            services.AddHttpCacheHeaders(expirationOpt =>
            {
                expirationOpt.MaxAge = 70;
                expirationOpt.CacheLocation = CacheLocation.Private;
            },
            validationOpt =>
            {
                validationOpt.MustRevalidate = false;
            });
        }

        public static void ConfigureRateLimitingOptions(this IServiceCollection services) 
        {
            var rateLimitRules = new List<RateLimitRule>() {
                new RateLimitRule()
                {
                    Endpoint="*",
                    Limit=5,
                    Period="1m"

                }

            };
            services.Configure<IpRateLimitOptions>(opt =>
            {
                opt.GeneralRules = rateLimitRules;
            });
            services.AddSingleton<IRateLimitCounterStore, MemoryCacheRateLimitCounterStore>();
            services.AddSingleton<IIpPolicyStore, MemoryCacheIpPolicyStore>();
            services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();
            services.AddSingleton<IProcessingStrategy, AsyncKeyLockProcessingStrategy>();  
        }

        public static void ConfigureIdentity(this IServiceCollection services)
        {
            var builder = services.AddIdentity<User, IdentityRole>(opt =>
            {
                opt.Password.RequireDigit = true;
                opt.Password.RequireLowercase = false;
                opt.Password.RequireUppercase = false;
                opt.Password.RequireNonAlphanumeric = false;
                opt.Password.RequiredLength = 6;

                opt.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<RepositoryContext>()
            .AddDefaultTokenProviders();
        }

        public static void ConfigureJWT(this IServiceCollection services, IConfiguration configuration)
        {
            var jwtSettings = configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings["secretKey"];

            services.AddAuthentication(opt =>
            {
                //DefaultAuthenticateScheme: Sunucuya bir istek geldiğinde kullanıcının kimliğini nasıl tespit edeceğini söyler.
                //Bu ayar sayesinde sistem, gelen isteğin "Authorization: Bearer <token>" başlığına bakar.
                opt.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;

                //DefaultChallengeScheme: Token'ı olmayan veya geçersiz olan biri [Authorize] ile korunan bir endpoint'e
                //erişmeye çalışırsa nasıl tepki verileceğini belirler. 401 Unauthorized döner.
                opt.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;

                //token doğrulama kuralları
            }).AddJwtBearer(opt =>
                opt.TokenValidationParameters=new TokenValidationParameters
                {
                    ValidateIssuer = true, //Bu token gerçekten bizim API'miz tarafından mı üretilmiş diye kkontrol
                    ValidateAudience = true,//token gerçekten bizim izin verdiğimiz istemci/uygulama için mi üretilmiş?
                    ValidateLifetime = true,

                    //Token'ın Signature  kısmını bizim secretKey ile yeniden hesaplayıp karşılaştırır.
                    //Biri Payload'daki rolünü "Admin" yapıp göndermeye çalışırsa imza tutmaz ve burada yakalanır.
                    ValidateIssuerSigningKey = true,
                   
                    
                    ValidIssuer = jwtSettings["validIssuer"],
                    ValidAudience = jwtSettings["validAudience"],

                    //Kriptografik algoritmalar string değil, byte dizisi ile çalışır;
                    //Encoding.UTF8.GetBytes bu dönüşümü yapar.
                    //SymmetricSecurityKey ise token'ı hem imzalarken hem de doğrularken aynı gizli anahtarın
                    //(simetrik şifreleme) kullanıldığını belirtir.
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
                }
            );
        }
    }

}
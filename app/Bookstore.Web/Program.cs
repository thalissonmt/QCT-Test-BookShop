
    using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using System.Data.Entity.SqlServer;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Diagnostics;

namespace Bookstore
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add configuration sources
            builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true);
            builder.Configuration.AddEnvironmentVariables();

            // Store configuration in static ConfigurationManager
            ConfigurationManager.Configuration = builder.Configuration;

            // Add database connection string
            var connectionString = builder.Configuration.GetConnectionString("BookstoreDatabaseConnection");
            if (string.IsNullOrEmpty(connectionString))
            {
                // Use the connection string from web.config as fallback
                connectionString = "Server=(localdb)\\MSSQLLocalDB;Initial Catalog=BookStoreClassic;MultipleActiveResultSets=true;Integrated Security=SSPI;";

                // Add it to the configuration
                builder.Services.AddSingleton<IConfiguration>(config =>
                {
                    var configBuilder = new ConfigurationBuilder()
                        .AddConfiguration(builder.Configuration)
                        .AddInMemoryCollection(new Dictionary<string, string>
                        {
                            { "ConnectionStrings:BookstoreDatabaseConnection", connectionString }
                        });
                    return configBuilder.Build();
                });
            }

            // Add services to the container (formerly ConfigureServices)
            builder.Services.AddControllersWithViews();

            // Configure client-side validation (from web.config appSettings)
            builder.Services.AddMvc()
                .AddMvcOptions(options => {
                    // Equivalent to registering global filters
                    FilterConfig.RegisterGlobalFilters(options.Filters);
                });

            // Configure logging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            // Add service configurations from appSettings
            var environment = builder.Configuration["Environment"] ?? "Development";
            var authService = builder.Configuration["Services/Authentication"] ?? "local";
            var dbService = builder.Configuration["Services/Database"] ?? "local";
            var fileService = builder.Configuration["Services/FileService"] ?? "local";
            var imageValidationService = builder.Configuration["Services/ImageValidationService"] ?? "local";
            var loggingService = builder.Configuration["Services/LoggingService"] ?? "local";

            var app = builder.Build();

            // Configure the HTTP request pipeline (formerly Configure method)
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

// Configure bundles - using a middleware approach instead of the old bundle config
            app.UseMiddleware<BundleMiddleware>();

            app.UseRouting();

            app.UseAuthorization();

            // Configure routes
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");

                // Register all areas
                endpoints.MapControllerRoute(
                    name: "areas",
                    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
            });

            // Global error handling
            app.Use(async (context, next) =>
            {
                try
                {
                    await next();
                }
                catch (Exception ex)
                {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                    logger.LogError(ex, "An unhandled exception occurred");
                    throw;
                }
            });

            app.Run();
        }
    }
        
    public class ConfigurationManager
    {
        public static IConfiguration Configuration { get; set; }
    }

    // Classes migrated from Global.asax.cs
    public static class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new CustomExceptionFilter());
        }

        public static void RegisterGlobalFilters(FilterCollection filters)
        {
            filters.Add(new CustomExceptionFilter());
        }
    }

    // Custom exception filter to replace HandleErrorAttribute
    public class CustomExceptionFilter : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            // Log the exception
            var logger = context.HttpContext.RequestServices.GetService<ILogger<CustomExceptionFilter>>();
            logger?.LogError(context.Exception, "An unhandled exception occurred");

            // Mark the exception as handled
            context.ExceptionHandled = true;

            // Redirect to error view
            context.Result = new ViewResult
            {
                ViewName = "~/Views/Shared/Error.cshtml"
            };
        }
    }

    public static class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );
        }
    }

    public static class BundleConfig
    {
        public static void RegisterBundles(BundleCollection bundles)
        {
            // Add your bundle registrations here
        }
    }

    // ASP.NET Core bundling configuration
    public static class BundlingConfig
    {
        public static void ConfigureBundles(IServiceCollection services)
        {
            // Configure bundling options here
        }
    }

    // Bundle middleware for ASP.NET Core
    public class BundleMiddleware
    {
        private readonly RequestDelegate _next;

        public BundleMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Process bundles if needed
            // For now, just pass through to the next middleware
            await _next(context);
        }
    }

    // Legacy compatibility classes
    public class RouteCollection
    {
        public void IgnoreRoute(string url) { }

        public void MapRoute(string name, string url, object defaults)
        {
            // This is just a placeholder for compatibility
        }
    }

    public class GlobalFilterCollection
    {
        public void Add(object filter) { }
    }

    public class BundleCollection
    {
        // Placeholder for compatibility
    }

    public static class BundleTable
    {
        public static BundleCollection Bundles { get; } = new BundleCollection();
    }

    public static class RouteTable
    {
        public static RouteCollection Routes { get; } = new RouteCollection();
    }

    public class UrlParameter
    {
        public static object Optional { get; } = null;
    }
}
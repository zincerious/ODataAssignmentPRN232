using Microsoft.AspNetCore.OData;
using Microsoft.EntityFrameworkCore;
using Microsoft.OData.Edm;
using Microsoft.OData.ModelBuilder;
using Microsoft.OpenApi.Models;
using ODataRepositories;
using ODataRepositories.Models;
using ODataServices;

namespace ODataAssignment.ThangTQ
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddDbContext<ODataAssignmentContext>(options =>
            {
                options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
            });

            static IEdmModel GetEdmModel()
            {
                var odataBuilder = new ODataConventionModelBuilder();
                odataBuilder.EntitySet<Location>("Locations");
                odataBuilder.EntitySet<Timeseries>("Timeseries");
                odataBuilder.EntitySet<DailyReport>("DailyReports");
                return odataBuilder.GetEdmModel();
            }

            builder.Services.AddScoped<LocationRepository>();
            builder.Services.AddScoped<TimeseriesRepository>();
            builder.Services.AddScoped<DailyReportRepository>();
            builder.Services.AddScoped<ICovidService, CovidService>();
            builder.Services.AddScoped<IDailyReportsService, DailyReportsService>();

            builder.Services.AddControllers().AddOData(options =>
            {
                options.Select().Filter().OrderBy().Expand().SetMaxTop(10000).Count();
                options.AddRouteComponents("odata", GetEdmModel());
            });

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAll", policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyMethod()
                          .AllowAnyHeader();
                });
            });
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SupportNonNullableReferenceTypes();
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "ODataAssignment",
                    Version = "v1",
                    Description = "OData Assignment"
                });
            });

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/v1/swagger.json", "ODataAssignment v1");
                });
            }

            // Configure the HTTP request pipeline.
            app.UseRouting();
            app.UseHttpsRedirection();

            app.UseAuthorization();

            app.UseStaticFiles();
            app.UseCors("AllowAll");
            app.MapControllers();

            app.Run();
        }
    }
}

using ClaimTrack.Data;
using ClaimTrack.Data.Reports;
using ClaimTrack.Services.Claims;
using ClaimTrack.Services.Common;
using ClaimTrack.Services.Payers;
using ClaimTrack.Services.Reports;
using ClaimTrack.Services.Users;
using ClaimTrack.Web;

using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// EF Core and Dapper use the same connection string.
var connectionString = builder.Configuration.GetConnectionString("ClaimTrack")
    ?? throw new InvalidOperationException("The ClaimTrack connection string is missing.");

builder.Services.Configure<DatabaseOptions>(options => options.ConnectionString = connectionString);
builder.Services.AddDbContext<ClaimTrackContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<IReportQueries, ReportQueries>();

// Read at startup, so a missing or unknown time zone stops the app instead of giving wrong dates.
var businessTimeZone = builder.Configuration["BusinessTimeZone"]
    ?? throw new InvalidOperationException("The BusinessTimeZone setting is missing.");
builder.Services.AddSingleton<TimeProvider>(new BusinessTimeProvider(TimeZoneInfo.FindSystemTimeZoneById(businessTimeZone)));

builder.Services.AddScoped<IPayerService, PayerService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IReportService, ReportService>();

builder.Services.AddProblemDetails();
builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    var createResponse = options.InvalidModelStateResponseFactory;

    options.InvalidModelStateResponseFactory = context =>
    {
        var body = context.ActionDescriptor.Parameters.FirstOrDefault(p => p.BindingInfo?.BindingSource == BindingSource.Body);
        InvalidJsonErrors.Simplify(context.ModelState, body?.Name);
        return createResponse(context);
    };
});
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Show the XML comments from the controllers (Web) and the request and response classes (Contracts).
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "ClaimTrack.Web.xml"), includeControllerXmlComments: true);
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "ClaimTrack.Contracts.xml"));
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    // Logs unexpected errors and returns a 500 ProblemDetails without the exception details.
    app.UseExceptionHandler();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

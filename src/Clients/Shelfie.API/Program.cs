using Microsoft.OpenApi;
using Shelfie.Accessors;
using Shelfie.API;
using Shelfie.API.Endpoints;
using Shelfie.Managers;

var builder = WebApplication.CreateBuilder(args);

// The demo clock replaces the system clock everywhere (Accessors register the system one only if none exists).
var demoClock = new DemoTimeProvider();
builder.Services.AddSingleton<TimeProvider>(demoClock);
builder.Services.AddSingleton(demoClock);

var connectionString = builder.Configuration.GetConnectionString("Shelfie") ?? "Data Source=shelfie.db";
builder.Services.AddShelfieAccessors(connectionString, builder.Configuration);
builder.Services.AddShelfieManagers();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ShelfieExceptionHandler>();

builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    // Lets Swagger UI's "Authorize" button set the fake login header.
    o.AddSecurityDefinition("FakeLogin", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = CurrentUser.HeaderName,
        Description = "Demo login: paste a User id (from GET /api/users).",
    });
});
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI(); // /swagger

// Not in Development: the site calls the API over http, and an upload stream cannot be sent again after a redirect.
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseCors();

app.MapHealthChecks("/health"); // heartbeat
app.MapShelfieApi();

// The adjustable clock is a demo feature: Development, or when Demo:Enabled is true.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Demo:Enabled"))
    app.MapDemoClock();

await app.Services.EnsureShelfieDatabaseAsync();

// Demo data is on by default in Development; set Demo:Seed to true/false to override.
if (app.Configuration.GetValue("Demo:Seed", app.Environment.IsDevelopment()))
    await DemoSeeder.SeedAsync(app.Services);

app.Run();

// Lets the API test project host the app with WebApplicationFactory.
public partial class Program;

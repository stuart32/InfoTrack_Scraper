using InfoTrack.Api.Configuration;
using InfoTrack.Core.Configuration;
using InfoTrack.Core.Interfaces;
using InfoTrack.Infrastructure.Adapters;
using InfoTrack.Infrastructure.Repositories;
using InfoTrack.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(opts =>
    {
        opts.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

builder.Services.AddProblemDetails();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opts =>
{
    opts.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "InfoTrack Solicitor Prospecting API",
        Version = "v1",
        Description = "Scrapes conveyancing solicitor listings and derives ranked firm data for sales prospecting."
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("SpaPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var runStoreConfig = builder.Configuration.GetSection("RunStore").Get<RunStoreConfig>() ?? new RunStoreConfig();
// Resolve a relative store path from the solution root so it's stable across run locations.
var solutionRoot = FindSolutionRoot(builder.Environment.ContentRootPath);
var runStorePath = Path.IsPathRooted(runStoreConfig.FilePath)
    ? runStoreConfig.FilePath
    : Path.Combine(solutionRoot, runStoreConfig.FilePath);
builder.Services.AddSingleton<IRunRepository>(new JsonFileRunRepository(runStorePath));

// Register an adapter for each enabled source in config.
var siteConfigs = builder.Configuration.GetSection("SiteConfigs").Get<List<SiteConfig>>() ?? new();
foreach (var site in siteConfigs.Where(s => s.Enabled))
{
    switch (site.Name)
    {
        case SolicitorsComAdapter.SiteName:
            builder.Services.AddSingleton<ISiteAdapter>(_ => new SolicitorsComAdapter(site));
            break;
        case SolicitorDirectoryAdapter.SiteName:
            builder.Services.AddSingleton<ISiteAdapter>(_ => new SolicitorDirectoryAdapter(site));
            break;
    }
}
builder.Services.AddSingleton<ListingDeriver>();
builder.Services.AddSingleton<FirmDeriver>();
builder.Services.AddSingleton<ReportDeriver>();
builder.Services.AddSingleton<RunTrendDeriver>();
builder.Services.AddSingleton<IFirmRepository, DerivedFirmRepository>();
builder.Services.AddSingleton<ISolicitorService, SolicitorService>();
builder.Services.AddSingleton<ScrapeService>();

builder.Services.AddHttpClient("Scraper", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

var app = builder.Build();

app.UseExceptionHandler();

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("SpaPolicy");
app.MapControllers();

app.Run();

static string FindSolutionRoot(string startDir)
{
    var dir = new DirectoryInfo(startDir);
    while (dir is not null)
    {
        if (dir.EnumerateFiles("*.slnx").Any() || dir.EnumerateFiles("*.sln").Any())
            return dir.FullName;
        dir = dir.Parent;
    }
    return startDir;
}

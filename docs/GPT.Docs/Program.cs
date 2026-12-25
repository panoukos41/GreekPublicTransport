using Pennington.DocSite;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDocSite(() => new DocSiteOptions
{
    SiteTitle = "Greek Public Transport",
    SiteDescription = "Lines, stops, timetables and live arrivals for the buses of Athens (OASA).",
    CanonicalBaseUrl = "https://gpt.apps.panoukos41.com",
    GitHubUrl = "https://github.com/panoukos41/GreekPublicTransport",
    HeaderContent = """<a href="/">Greek Public Transport</a>""",
});

var app = builder.Build();

app.UseDocSite();

await app.RunDocSiteAsync(args);

using Pennington.DocSite;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDocSite(() => new DocSiteOptions
{
    SiteTitle = "Greek Public Transport",
    SiteDescription = "Lines, stops, timetables and live arrivals for the buses of Athens (OASA).",
    CanonicalBaseUrl = "https://gpt.apps.panoukos41.com",
    GitHubUrl = "https://github.com/panoukos41/GreekPublicTransport",
    HeaderContent = """<a href="/">Greek Public Transport</a>""",
    Favicons = new()
    {
        Icons =
        [
            new("/images/favicon.svg"),
            new("/images/icon.png") { Sizes = "512x512" },
            new("/images/icon.png") { Rel = "apple-touch-icon" },
        ],
    },
});

var app = builder.Build();

app.UseDocSite();

await app.RunDocSiteAsync(args);

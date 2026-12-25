using Microsoft.Extensions.DependencyInjection;
using System.CommandLine;

namespace GPT.UI.Console.Oasa;

public static class OasaCommand
{
    public static Command Create(IServiceProvider services)
    {
        var stages = new Argument<string[]>("stages")
        {
            Description = "What to download. Default: lines routes stops schedules. A stage that needs another one reads it from the output directory.",
            Arity = ArgumentArity.ZeroOrMore,
        };
        stages.AcceptOnlyFromAmong(DownloadOptions.StageNames);

        var output = new System.CommandLine.Option<string?>("--output", "-o")
        {
            Description = "Directory to write the data to. Default: <working directory>/artifacts/oasa.",
        };

        var concurrency = new System.CommandLine.Option<int>("--concurrency", "-c")
        {
            Description = "How many requests run at the same time.",
            DefaultValueFactory = _ => 5,
        };

        var noRaw = new System.CommandLine.Option<bool>("--no-raw")
        {
            Description = "Do not save every response as the api returned it under raw/.",
        };

        var download = new Command("download", "Download the OASA data as json files.")
        {
            stages,
            output,
            concurrency,
            noRaw,
        };

        download.SetAction((parseResult, cancellationToken) =>
        {
            var options = new DownloadOptions(
                parseResult.GetValue(stages) ?? [],
                parseResult.GetValue(output),
                parseResult.GetValue(concurrency),
                Raw: !parseResult.GetValue(noRaw));

            return services.GetRequiredService<OasaDownloader>().ExecuteAsync(options, cancellationToken);
        });

        return new Command("oasa", "OASA data commands.") { download };
    }
}

global using Spectre.Console;
global using System;
global using System.Linq;
global using System.Threading.Tasks;
using Flurl.Http;
using GPT.UI.Console.Oasa;
using Microsoft.Extensions.DependencyInjection;
using System.CommandLine;

// Every response the OASA client gets can be saved as it is, see the download command.
var capture = new RawCapture();

var services = new ServiceCollection()
    .AddSingleton(capture)
    .AddSingleton<IFlurlClient>(new FlurlClient(new HttpClient(capture) { Timeout = TimeSpan.FromSeconds(30) }))
    .AddBusFeature()
    .AddSingleton<OasaDownloader>()
    .BuildServiceProvider();

var root = new RootCommand("Greek Public Transport tools.")
{
    OasaCommand.Create(services),
};

return await root.Parse(args).InvokeAsync();

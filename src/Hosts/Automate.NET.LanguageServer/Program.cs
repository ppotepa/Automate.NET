using Automate.NET.Hosting;
using Automate.NET.LanguageServer;
using Automate.NET.Tooling;
using Microsoft.Extensions.DependencyInjection;

using ServiceProvider host = AutomateHost.Create();
AutomateDocumentService documents = host.GetRequiredService<AutomateDocumentService>();
var server = new LspServer(documents, Console.OpenStandardInput(), Console.OpenStandardOutput());
await server.RunAsync();

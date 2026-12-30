Console.WriteLine("Native process execution in Automate.NET");
var version = await Dotnet("--version");
Console.WriteLine("Installed .NET version:");
Console.WriteLine(version);

var status = await Git("status --short");
if (status.Length == 0)
    Console.WriteLine("The working tree is clean.");
else
{
    Console.WriteLine("The working tree contains changes.");
    Console.WriteLine(status);
}

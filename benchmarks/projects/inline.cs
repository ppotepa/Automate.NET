using System.Xml.Linq;
using static Automate.NET.Hosting.AutomateProcess;

{
    Console.WriteLine(await Git("rev-parse --abbrev-ref HEAD"));
}

{
    var groups = (await Git("ls-files -- src")).Split('\n').GroupBy(path => Path.GetExtension(path.TrimEnd()));
    foreach (var group in groups.OrderByDescending(g => g.Count()))
        Console.WriteLine($"{group.Key} {group.Count()}");
}

{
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
}

{
    var changes = await Git("log -5 --format=%s");
    var files = await Git("show --stat --format= HEAD");
    Console.WriteLine(changes);
    Console.WriteLine(files);
}

{
    Console.WriteLine($"{await Git("describe --always --tags")}+build.{await Git("rev-list --count HEAD")}");
}

{
    var sdks = await Dotnet("--list-sdks");
    var runtimes = await Dotnet("--list-runtimes");
    Console.WriteLine($"SDKs: {sdks.Split('\n').Length}");
    Console.WriteLine(string.Join('\n', runtimes.Split('\n').Where(x => x.StartsWith("Microsoft.NETCore.App "))));
}

{
    Console.WriteLine(string.Join(' ',
        await Git("rev-parse --abbrev-ref HEAD"),
        await Git("log -1 --format=%h"),
        await Git("log -1 --format=%s"),
        await Git("rev-list --count HEAD"),
        await Git("log --max-parents=0 --format=%as HEAD"),
        await Git("log -1 --format=%as")));
}

{
    var sdk = await Dotnet("--version");
    var tfm = XDocument.Parse(await Git("show HEAD:Directory.Build.props")).Descendants("TargetFramework").First().Value;
    Console.WriteLine($"SDK {sdk}, targeting {tfm}");
}

{
    Console.WriteLine($".NET {await Dotnet("--version")}, {await Git("--version")}");
}

Task<string> Git(string args) => CaptureAsync("git", args.Split());
Task<string> Dotnet(string flag) => CaptureAsync("dotnet", flag);

using System.Xml.Linq;

var sdk = await Dotnet("--version");
var target = await Git("show HEAD:Directory.Build.props");
var tfm = XDocument.Parse(target).Descendants("TargetFramework").First().Value;
Console.WriteLine($"SDK {sdk}, targeting {tfm}");

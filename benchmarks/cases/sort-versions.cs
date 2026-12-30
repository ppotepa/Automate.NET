using System.Xml.Linq;

var packages = XDocument.Load("Directory.Packages.props").Descendants("PackageVersion");
foreach (var package in packages.OrderBy(p => (string?)p.Attribute("Include")))
    Console.WriteLine($"{package.Attribute("Include")?.Value} {package.Attribute("Version")?.Value}");

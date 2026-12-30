using System.Xml.Linq;

using var input = File.OpenRead("results.xml");
var report = await XDocument.LoadAsync(input, LoadOptions.None, default);
foreach (var suite in report.Descendants("testsuite").Where(s => (int?)s.Attribute("failures") > 0))
    Console.WriteLine((string?)suite.Attribute("name"));

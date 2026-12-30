using System.Xml.Linq;

var props = XDocument.Load("Directory.Build.props");
var prefix = props.Descendants("VersionPrefix").Single().Value;
var suffix = props.Descendants("VersionSuffix").Single().Value;
Console.WriteLine(string.IsNullOrEmpty(suffix) ? prefix : $"{prefix}-{suffix}");

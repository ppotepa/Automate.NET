string[] urls = File.ReadAllLines("services.txt");
var regions = await GitEach(urls, 3, url => ["config", "--file", "routes.ini", "--get-urlmatch", "deploy.region", url]);
foreach (var (url, region) in urls.Zip(regions))
    Console.WriteLine($"{new Uri(url).AbsolutePath} -> {region}");

try
{
    Console.WriteLine(await File.ReadAllTextAsync("demo/data/optional-note.txt"));
}
catch (FileNotFoundException)
{
    Console.WriteLine("No note");
}

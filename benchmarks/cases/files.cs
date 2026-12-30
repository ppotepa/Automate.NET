Console.WriteLine(new DirectoryInfo("demo").GetFiles("*.auto").Sum(f => f.Length));

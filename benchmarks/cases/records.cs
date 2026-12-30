var user = new User("Ada", 42);
Console.WriteLine($"{user.Name} is {user.Age}.");

record User(string Name, int Age);

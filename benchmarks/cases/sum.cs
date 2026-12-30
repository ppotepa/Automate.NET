int[] numbers = [3, 5, 2, 8];
Console.WriteLine(numbers.Where(n => n > 2).Sum(n => (long)n));

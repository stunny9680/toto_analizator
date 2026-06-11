namespace TotoAnalizator;

public sealed class Draw
{
    public int Year { get; }
    public int[] Numbers { get; }

    public Draw(int year, int[] numbers)
    {
        Year = year;
        Numbers = numbers;
    }

    public override string ToString() =>
        $"{Year}: {string.Join(", ", Numbers)}";
}

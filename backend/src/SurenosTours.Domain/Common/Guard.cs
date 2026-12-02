namespace SurenosTours.Domain.Common;

internal static class Guard
{
    public static string Text(string value, int maximumLength, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maximumLength)
            throw new ArgumentException($"A non-empty value of at most {maximumLength} characters is required.", name);
        return value.Trim();
    }

    public static Guid Id(Guid value, string name)
    {
        if (value == Guid.Empty) throw new ArgumentException("An identifier cannot be empty.", name);
        return value;
    }

    public static Guid? OptionalId(Guid? value, string name) =>
        value is null ? null : Id(value.Value, name);

    public static T Defined<T>(T value) where T : struct, Enum =>
        Enum.IsDefined(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));

    public static decimal Money(decimal value)
    {
        if (value <= 0 || value > 9999999999999999.99m || decimal.Round(value, 2) != value)
            throw new ArgumentOutOfRangeException(nameof(value), "Use a positive decimal(18,2) amount.");
        return value;
    }

    public static int Positive(int value, string name) =>
        value > 0 ? value : throw new ArgumentOutOfRangeException(name);
}

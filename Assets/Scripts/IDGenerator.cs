using System;

/// <summary>
/// Generates short, globally unique, timestamp-based Base62 IDs.
/// </summary>
public static class IDGenerator
{
    private const string Alphabet = "0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ";

    /// <summary>
    /// Returns a Base62-encoded string of the current UTC millisecond timestamp.
    /// Example output: "pk094e"
    /// </summary>
    public static string NewID()
    {
        return ToBase62(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }




   //old          $"{userManager.ID}-{IDGenerator.NewID()}";



    /// <summary>
    /// Converts any non-negative long value to its Base62 representation.
    /// Uses a digits-first alphabet (0–9a–zA–Z) so lexicographic order matches chronological order.
    /// </summary>
    public static string ToBase62(long value)
    {
        if (value == 0) return "0";

        System.Text.StringBuilder result = new System.Text.StringBuilder();
        while (value > 0)
        {
            result.Insert(0, Alphabet[(int)(value % 62)]);
            value /= 62;
        }
        return result.ToString();
    }
}

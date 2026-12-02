public static class DeterministicRoll
{
    /// <summary>
    /// Returns a stable value in [0, 1) for a given house and day.
    /// </summary>
    public static double Roll(uint houseId, int day)
    {
        ulong x = ((ulong)houseId << 32) | (uint)day;

        // splitmix64 finalizer
        x += 0x9E3779B97F4A7C15UL;
        x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
        x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
        x ^= x >> 31;

        return (x >> 11) * (1.0 / (1UL << 53));
    }
}

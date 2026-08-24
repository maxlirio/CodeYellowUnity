// Seeded RNG — exact port of rng.js (FNV-1a + mulberry32) so deck layouts
// are deterministic from a string seed (co-op peers must match, Phase 6).
public class Rng
{
    uint a;

    public static uint HashStr(string s)
    {
        uint h = 2166136261u;
        for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619u; }
        return h;
    }

    public Rng(string seedStr) { a = HashStr(seedStr); }

    public float Next()
    {
        unchecked
        {
            a += 0x6D2B79F5u;
            uint t = a;
            t = (t ^ (t >> 15)) * (1u | t);
            t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ t;
            return (t ^ (t >> 14)) / 4294967296f;
        }
    }

    public int Int(int min, int max) { return min + (int)(Next() * (max - min + 1)); }
    public T Pick<T>(System.Collections.Generic.IReadOnlyList<T> arr) { return arr[(int)(Next() * arr.Count)]; }
    public bool Chance(float p) { return Next() < p; }
}

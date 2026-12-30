// The game's random generator. The game seeds it with the PC's uptime in milliseconds when a map loads.

// ---- the game's random generator and every roll the tool knows how to work out ----
public class Rng {
    public uint S;
    public int N;
    public Rng(uint s) { S = s; }

    public Rng(Rng o) {
        S = o.S;
        N = o.N;
    }

    public int Raw() {
        unchecked { S = S * 0x343FDu + 0x269EC3u; }
        N++;
        return (int)(S >> 17);
    }

    public int I(int k) { return (int)(((long)Raw() * k) >> 15); }
    public int R(int a, int b) { return a + (int)(((long)Raw() * (b - a)) >> 15); }
    public void Skip(int k) { for (int i = 0; i < k; i++) Raw(); }

    public T[] Shuffle<T>(T[] src) {
        T[] a = (T[])src.Clone();
        for (int i = 0; i < a.Length; i++) {
            int j = I(a.Length);
            T t = a[i];
            a[i] = a[j];
            a[j] = t;
        }
        return a;
    }
}

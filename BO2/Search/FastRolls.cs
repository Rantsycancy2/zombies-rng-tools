// Quick versions of the Buried and Die Rise rolls, for trying thousands of seeds.

using System;
using System.Linq;

// ---- what you saw on one restart, and the restart delay worked out from many of them, on either map ----
// Spawn, character and parts straight from a seed. The same rolls as Rise.Load and Rise.Begin, but quick enough to try thousands
// of seeds.
public class Peek {
    readonly uint mul = 1, add = 0;
    readonly int[] a = new int[19], c = new int[4];
    public int Spawn, Char;
    public readonly int[] Parts = new int[7];

    public Peek(int ticks) {
        unchecked {
            for (int i = 0; i < 56 + ticks; i++) {
                add = add * 0x343FDu + 0x269EC3u;
                mul *= 0x343FDu;
            }
        }
    }

    static int I(ref uint s, int k) {
        unchecked { s = s * 0x343FDu + 0x269EC3u; }
        return (int)(((s >> 17) * k) >> 15);
    }

    static void Mix(int[] l, ref uint s) {
        for (int i = 0; i < l.Length; i++) l[i] = i;
        for (int i = 0; i < l.Length; i++) {
            int j = I(ref s, l.Length), t = l[i];
            l[i] = l[j];
            l[j] = t;
        }
    }

    public Peek Read(uint T) {
        uint s;
        unchecked { s = T * mul + add; }
        Mix(a, ref s);
        int side = I(ref s, 100) > 50 ? 1 : 2;
        Spawn = -1;
        foreach (int x in a)
            if (Rise.Side[x] == side) {
                Spawn = x;
                break;
            }
        Mix(c, ref s);
        Char = c[0];
        I(ref s, 2);
        I(ref s, 2);
        for (int i = 0; i < 7; i++) Parts[i] = I(ref s, 2);
        return this;
    }
}

// The same for Buried: spawn, character and which power-ups could drop first (one bit for each of Core.FirstDrops)
public class PeekB {
    static readonly int[] Kind = Core.Pow.Select(p => Array.IndexOf(Core.FirstDrops, p)).ToArray(),
        Side = { 2, 1, 1, 2, 2, 2, 2, 1, 1, 1 };
    readonly int ticks;
    readonly int[] a = new int[10], b = new int[10], o = new int[10], c = new int[4];
    public int Spawn, Char, First;
    public PeekB(int ticks) { this.ticks = ticks; }

    static int I(ref uint s, int k) {
        unchecked { s = s * 0x343FDu + 0x269EC3u; }
        return (int)(((s >> 17) * k) >> 15);
    }

    static void Mix(int[] l, ref uint s) {
        for (int i = 0; i < l.Length; i++) {
            int j = I(ref s, l.Length), t = l[i];
            l[i] = l[j];
            l[j] = t;
        }
    }

    public PeekB Read(uint T) {
        uint s = T;
        for (int i = 0; i < 14; i++) I(ref s, 1);
        for (int i = 0; i < 10; i++) a[i] = i;
        Mix(a, ref s);
        Mix(a, ref s);
        First = 0;
        foreach (int x in a) {
            int k = Kind[x];
            if (k >= 0) First |= 1 << k;
            if (k >= 0 && k < 4) break;
        }
        for (int i = 0; i < 17 + ticks; i++) I(ref s, 1);
        for (int i = 0; i < 10; i++) o[i] = i;
        Mix(o, ref s);
        int side = I(ref s, 100) > 50 ? 1 : 2;
        Spawn = -1;
        foreach (int x in o)
            if (Side[x] == side) {
                Spawn = x;
                break;
            }
        for (int i = 0; i < 4; i++) c[i] = i;
        Mix(c, ref s);
        Char = c[0];
        return this;
    }
}

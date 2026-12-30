// The countdown beeps.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// ---- the beeps. They are written into the sound buffer half a second ahead at the exact sample, so a busy PC can't make them
// late ----
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] public class MMDevices { }

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMDevices {
    void Enum(int a, int b, out IntPtr c);
    void GetDefault(int flow, int role, out IMMDevice d);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMDevice {
    void Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}

[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioClient {
    void Initialize(int share, uint flags, long buffer, long period, IntPtr format, IntPtr session);
    void GetBufferSize(out uint n);
    void GetStreamLatency(out long t);
    void GetCurrentPadding(out uint n);
    void IsFormatSupported(int share, IntPtr f, out IntPtr c);
    void GetMixFormat(out IntPtr f);
    void GetDevicePeriod(out long a, out long b);
    void Start();
    void Stop();
    void Reset();
    void SetEventHandle(IntPtr h);
    void GetService(ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}

[ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioRender {
    void GetBuffer(uint n, out IntPtr p);
    void ReleaseBuffer(uint n, int flags);
}

[ComImport, Guid("CD63314F-3FBA-4A1B-812C-EF96358728E7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioClock {
    void GetFrequency(out ulong f);
    void GetPosition(out ulong pos, out ulong qpc);
}

public class Beeper {
    // cue: the long beep, in 100 ns units of the PC's precise clock
    public static float Volume = 0.35f;
    public string Error;
    public volatile bool Off;
    public long Latency;
    readonly double cue;

    public Beeper(double cue) {
        this.cue = cue;
        new Thread(Run) { IsBackground = true, Priority = ThreadPriority.Highest }.Start();
    }

    public static IAudioClient Open(uint flags, out int rate, out int ch) {
        IMMDevice d;
        ((IMMDevices)new MMDevices()).GetDefault(0, 0, out d);
        object o;
        var id = typeof(IAudioClient).GUID;
        d.Activate(ref id, 23, IntPtr.Zero, out o);
        var c = (IAudioClient)o;
        IntPtr f;
        c.GetMixFormat(out f);
        bool plain = Marshal.ReadInt16(f, 14) == 32
            && (Marshal.ReadInt16(f, 0) == 3 || Marshal.ReadInt16(f, 0) == -2 && Marshal.ReadInt32(f, 24) == 3);
        // 48,000 samples a second, two channels, floats; Windows converts it
        if (!plain) {
            f = Marshal.AllocCoTaskMem(18);
            Marshal.Copy(new short[] { 3, 2, -17536, 0, -9216, 5, 8, 32, 0 }, 0, f, 9);
            flags |= 0x88000000;
        }
        rate = Marshal.ReadInt32(f, 4);
        ch = Marshal.ReadInt16(f, 2);
        c.Initialize(0, flags, 5000000, 0, f, IntPtr.Zero);
        Marshal.FreeCoTaskMem(f);
        return c;
    }

    void Run() {
        IAudioClient c = null;
        try {
            int rate, ch;
            c = Open(0, out rate, out ch);
            uint size;
            c.GetBufferSize(out size);
            c.GetStreamLatency(out Latency);
            object o;
            var id = typeof(IAudioRender).GUID;
            c.GetService(ref id, out o);
            var r = (IAudioRender)o;
            id = typeof(IAudioClock).GUID;
            c.GetService(ref id, out o);
            var k = (IAudioClock)o;
            ulong freq;
            k.GetFrequency(out freq);
            long done = 0;
            IntPtr p;
            r.GetBuffer(size / 2, out p);
            r.ReleaseBuffer(size / 2, 2);
            done = size / 2;
            c.Start();
            var zero = new List<double>();
            var start = new long[5];
            var buf = new float[size * ch];
            while (!Off) {
                ulong pos, q;
                k.GetPosition(out pos, out q);
                if (pos > 0) zero.Add(q - pos * 1e7 / freq);
                if (zero.Count > 25) zero.RemoveAt(0);
                double z = zero.Count == 0 ? 0 : zero.OrderBy(x => x).ElementAt(zero.Count / 2);
                uint pad;
                c.GetCurrentPadding(out pad);
                int n = (int)(size - pad);
                if (zero.Count < 5) n = Math.Min(n, Math.Max(0, (int)(size / 2 - pad)));
                if (n > 0) {
                    Array.Clear(buf, 0, buf.Length);
                    if (zero.Count > 0)
                        for (int b = 4; b >= 0; b--) {
                            // fixed once the writing gets there; -1 = too late for this one
                            if (start[b] == 0) {
                                long s = (long)Math.Round((cue - b * 1e7 - z) / 1e7 * rate);
                                if (s > done + n) continue;
                                start[b] = s < done ? -1 : s;
                            }
                            if (start[b] < 0) continue;
                            int len = rate * (b > 0 ? 60 : 180) / 1000;
                            double hz = b > 0 ? 660 : 1320;
                            for (long i = Math.Max(done, start[b]); i < Math.Min(done + n, start[b] + len); i++) {
                                long t = i - start[b];
                                double e = Math.Min(1, Math.Min((t + 1) / (rate * 0.001), (len - t) / (rate * 0.01)));
                                for (int x = 0; x < ch; x++)
                                    buf[(i - done) * ch + x] = (float)(Volume * e * Math.Sin(2 * Math.PI * hz * t / rate));
                            }
                        }
                    r.GetBuffer((uint)n, out p);
                    Marshal.Copy(buf, 0, p, n * ch);
                    r.ReleaseBuffer((uint)n, 0);
                    done += n;
                }
                if (zero.Count > 0 && q > cue + 4e6) break;
                Thread.Sleep(15);
            }
        } catch (Exception e) {
            Error = e.Message;
        } finally {
            if (c != null)
                try {
                    c.Stop();
                    Marshal.ReleaseComObject(c);
                } catch {
                }
        }
    }
}

// The keys the tool can use, what they are called and how they are saved.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

public partial class Helper {
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint how);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetKeyNameText(int l, StringBuilder s, int n);

    // these are saved by name, as in every version before. All others are saved as # and their number
    static readonly List<Tuple<string, int>> Keys2 = Enumerable.Range(1, 12).Select(i => Tuple.Create("F" + i, 0x6F + i))
        .Concat(new[] { Tuple.Create("Insert", 0x2D), Tuple.Create("Home", 0x24), Tuple.Create("End", 0x23),
        Tuple.Create("Page Up", 0x21), Tuple.Create("Page Down", 0x22), Tuple.Create("Delete", 0x2E), Tuple.Create("Mouse 3", 4),
        Tuple.Create("Mouse 4", 5), Tuple.Create("Mouse 5", 6) })
        .Concat(Enumerable.Range(0, 10).Select(i => Tuple.Create("Numpad " + i, 0x60 + i)))
        .Concat(Enumerable.Range(0, 10).Select(i => Tuple.Create("" + i, 0x30 + i)))
        .Concat(Enumerable.Range(0, 26).Select(i => Tuple.Create("" + (char)(65 + i), 0x41 + i))).ToList();

    static readonly Dictionary<int, string> MoreNames = new Dictionary<int, string> {
        { 0x08, "Backspace" }, { 0x09, "Tab" }, { 0x0D, "Enter" }, { 0x14, "Caps Lock" }, { 0x20, "Space" },
        { 0x25, "Left arrow" }, { 0x26, "Up arrow" }, { 0x27, "Right arrow" }, { 0x28, "Down arrow" }, { 0x5D, "Menu" },
        { 0x6A, "Numpad *" }, { 0x6B, "Numpad +" }, { 0x6D, "Numpad -" }, { 0x6E, "Numpad ." }, { 0x6F, "Numpad /" },
        { 0x90, "Num Lock" }, { 0x91, "Scroll Lock" }, { 0xA0, "Left Shift" }, { 0xA1, "Right Shift" }, { 0xA2, "Left Ctrl" },
        { 0xA3, "Right Ctrl" }, { 0xA4, "Left Alt" }, { 0xA5, "Right Alt" } };

    // 0 = no key
    static string KeyName(int vk) {
        if (vk == 0) return "Off";
        var k = Keys2.Find(x => x.Item2 == vk);
        if (k != null) return k.Item1;
        string s;
        if (MoreNames.TryGetValue(vk, out s)) return s;
        if (vk >= 0x7C && vk <= 0x87) return "F" + (vk - 0x6F);
        // what the key types on this keyboard layout
        int c = Typed(vk);
        if (c > 32) return char.ToUpperInvariant((char)c) + (vk == 0xE2 && c == Typed(0xDC) ? " (left)" : "");
        var b = new StringBuilder(40);
        uint scan = MapVirtualKey((uint)vk, 0);
        return scan != 0 && GetKeyNameText((int)scan << 16, b, 40) > 0 ? b.ToString() : "Key " + vk;
    }

    static int Typed(int vk) { return (int)(MapVirtualKey((uint)vk, 2) & 0x7FFF); }

    static string KeyLine(int vk) { return vk == 0 || Keys2.Any(x => x.Item2 == vk) ? KeyName(vk) : "#" + vk; }

    static int ReadKey(string s) {
        int v;
        if (s.StartsWith("#")) return int.TryParse(s.Substring(1), out v) && v > 6 && v < 255 && Refused(v) == "" ? v : 0;
        var k = Keys2.Find(x => x.Item1 == s);
        return k == null ? 0 : k.Item2;
    }

    // why a key can't be used, "" = it can
    static string Refused(int vk) {
        if (vk == 0x1B) return "Esc only cancels.";
        if (vk == 0x5B || vk == 0x5C) return "The Windows key can't be used, because it opens the Start menu.";
        if (vk == 0x2C) return "Print Screen can't be used, because Windows takes screenshots with it.";
        if (vk == 0x13) return "Pause can't be used, because it is never held down long enough to be noticed.";
        if (vk == 0x10 || vk == 0x11 || vk == 0x12) return "Windows didn't say which of the two keys that was.";
        if (vk < 4 || vk == 7 || vk == 0x5F || vk >= 0xA6 && vk <= 0xB7 || vk == 0xE5 || vk == 0xE7 || vk > 0xFE)
            return "That key can't be used. Try another one.";
        return "";
    }

    static string Short3(int vk) {
        return vk == 0 ? "" : KeyName(vk).Replace("Numpad ", "N").Replace("Page Up", "PgUp").Replace("Page Down", "PgDn")
            .Replace("Insert", "Ins").Replace("Delete", "Del").Replace("Mouse ", "M").Replace(" arrow", "")
            .Replace("Backspace", "Bksp").Replace("Left ", "L").Replace("Right ", "R").Replace(" Lock", "") + ": ";
    }
}

# 網頁版用的中文字型：瀏覽器裡沒有 Windows 字型，所以把 Noto（SIL OFL 授權，可以散布）裡用得到的字抽出來做成小檔。
# 用法：powershell -File make_font.ps1 -Out ..\MinguoRider\Assets\Resources\Web
param([string]$Out = "$PSScriptRoot\..\MinguoRider\Assets\Resources\Web", [string]$Src = "$PSScriptRoot\..\MinguoRider\Assets\Scripts")
$code = @'
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Runtime.InteropServices; using System.Text;
public static class FontMaker
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct LOGFONT { public int h, w, esc, ori, weight; public byte it, un, st, cs, op, cp, q, pf; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string face; }
    [StructLayout(LayoutKind.Sequential)] struct GM { public uint bx, by; public int ox, oy; public short ix, iy; }
    [StructLayout(LayoutKind.Sequential)] struct MAT2 { public int a, b, c, d; }
    [DllImport("gdi32", CharSet = CharSet.Unicode)] static extern IntPtr CreateFontIndirectW(ref LOGFONT f);
    [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr h); [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32", CharSet = CharSet.Unicode)] static extern uint GetGlyphOutlineW(IntPtr dc, uint ch, uint fmt, out GM gm, uint n, byte[] buf, ref MAT2 m);
    [DllImport("gdi32", CharSet = CharSet.Unicode)] static extern uint GetGlyphIndicesW(IntPtr dc, string s, int n, ushort[] g, uint fl);
    [DllImport("gdi32", CharSet = CharSet.Unicode)] static extern int GetTextFaceW(IntPtr dc, int n, StringBuilder b);
    class W { public MemoryStream s = new MemoryStream(); public void U8(int v) { s.WriteByte((byte)v); } public void U16(int v) { U8(v >> 8); U8(v); } public void U32(long v) { U16((int)(v >> 16)); U16((int)v); } public byte[] A { get { return s.ToArray(); } } }
    struct P { public int x, y; public bool on; public P(int a, int b, bool o) { x = a; y = b; on = o; } }
    static int Fx(byte[] b, int i) { int v = BitConverter.ToInt32(b, i); return (int)Math.Round(v / 65536.0); }

    public static string Make(string face, int weight, string chars, string name, string path)
    {
        const int EM = 1000; var lf = new LOGFONT { h = -EM, weight = weight, cs = 1, op = 7, face = face }; var dc = CreateCompatibleDC(IntPtr.Zero); SelectObject(dc, CreateFontIndirectW(ref lf)); var fn = new StringBuilder(64); GetTextFaceW(dc, 64, fn);
        var id = new MAT2 { a = 65536, d = 65536 }; var cs = chars.Distinct().Where(c => c >= ' ').OrderBy(c => c).ToList(); var gi = new ushort[1];
        var glyf = new W(); var loca = new List<int>(); var adv = new List<int>(); var lsb = new List<int>(); var map = new List<char>(); int maxP = 0, maxC = 0, X0 = 0, Y0 = 0, X1 = 0, Y1 = 0;
        loca.Add(0); adv.Add(EM); lsb.Add(0);      // .notdef
        foreach (char c in cs)
        {
            GetGlyphIndicesW(dc, c.ToString(), 1, gi, 1); if (gi[0] == 0xffff) continue; GM gm; uint n = GetGlyphOutlineW(dc, c, 2 | 0x100, out gm, 0, null, ref id); if (n == 0xffffffff) continue; var b = new byte[n]; if (n > 0) GetGlyphOutlineW(dc, c, 2 | 0x100, out gm, n, b, ref id);
            loca.Add((int)glyf.s.Length); map.Add(c); adv.Add(gm.ix); var all = new List<List<P>>(); int i = 0;
            while (i < n)
            {
                int end = i + BitConverter.ToInt32(b, i); var o = new List<P>(); int sx = Fx(b, i + 8), sy = Fx(b, i + 12); o.Add(new P(sx, sy, true)); i += 16;
                while (i < end)
                {
                    int t = BitConverter.ToUInt16(b, i), k = BitConverter.ToUInt16(b, i + 2); i += 4;
                    for (int q = 0; q < k; q++) { int x = Fx(b, i + q * 8), y = Fx(b, i + q * 8 + 4); o.Add(new P(x, y, t == 1 || q == k - 1)); } i += k * 8;
                }
                while (o.Count > 1 && o[o.Count - 1].on && o[o.Count - 1].x == sx && o[o.Count - 1].y == sy) o.RemoveAt(o.Count - 1);
                if (o.Count > 2) all.Add(o);
            }
            if (all.Count == 0) { lsb.Add(0); continue; }
            var f = all.SelectMany(o => o).ToList(); int x0 = f.Min(p => p.x), x1 = f.Max(p => p.x), y0 = f.Min(p => p.y), y1 = f.Max(p => p.y); lsb.Add(x0); X0 = Math.Min(X0, x0); X1 = Math.Max(X1, x1); Y0 = Math.Min(Y0, y0); Y1 = Math.Max(Y1, y1); maxP = Math.Max(maxP, f.Count); maxC = Math.Max(maxC, all.Count);
            glyf.U16(all.Count); glyf.U16(x0); glyf.U16(y0); glyf.U16(x1); glyf.U16(y1); int e = -1; foreach (var o in all) { e += o.Count; glyf.U16(e); } glyf.U16(0);
            var xs = new W(); var ys = new W(); int px = 0, py = 0; foreach (var p in f) { int dx = p.x - px, dy = p.y - py; px = p.x; py = p.y; int fl = p.on ? 1 : 0; if (dx == 0) fl |= 16; else if (Math.Abs(dx) < 256) { fl |= 2 | (dx > 0 ? 16 : 0); xs.U8(Math.Abs(dx)); } else xs.U16(dx); if (dy == 0) fl |= 32; else if (Math.Abs(dy) < 256) { fl |= 4 | (dy > 0 ? 32 : 0); ys.U8(Math.Abs(dy)); } else ys.U16(dy); glyf.U8(fl); }
            glyf.s.Write(xs.A, 0, xs.A.Length); glyf.s.Write(ys.A, 0, ys.A.Length); while (glyf.s.Length % 4 != 0) glyf.U8(0);
        }
        int G = adv.Count; loca.Add((int)glyf.s.Length); var T = new SortedDictionary<string, byte[]>(StringComparer.Ordinal); W w; int asc = 880, desc = -120;
        w = new W(); w.U32(0x00010000); w.U32(0x00010000); w.U32(0); w.U32(0x5F0F3CF5); w.U16(3); w.U16(EM); w.U32(0); w.U32(0); w.U32(0); w.U32(0); w.U16(X0); w.U16(Y0); w.U16(X1); w.U16(Y1); w.U16(0); w.U16(8); w.U16(2); w.U16(1); w.U16(0); T["head"] = w.A;
        w = new W(); w.U32(0x00010000); w.U16(asc); w.U16(desc); w.U16(200); w.U16(adv.Max()); w.U16(X0); w.U16(0); w.U16(X1); w.U16(1); for (int k = 0; k < 7; k++) w.U16(0); w.U16(G); T["hhea"] = w.A;
        w = new W(); w.U32(0x00010000); w.U16(G); w.U16(maxP); w.U16(maxC); w.U16(0); w.U16(0); w.U16(1); for (int k = 0; k < 8; k++) w.U16(0); T["maxp"] = w.A;
        w = new W(); for (int k = 0; k < G; k++) { w.U16(adv[k]); w.U16(lsb[k]); } T["hmtx"] = w.A; w = new W(); foreach (int l in loca) w.U32(l); T["loca"] = w.A; T["glyf"] = glyf.A;
        w = new W(); w.U16(4); w.U16(EM * 9 / 10); w.U16(weight); w.U16(5); w.U16(0); foreach (int v in new[] { 650, 600, 0, 75, 650, 600, 0, 350, 50, 260, 0 }) w.U16(v); for (int k = 0; k < 10; k++) w.U8(0); w.U32(0); w.U32(0); w.U32(0); w.U32(0); w.U32(0x4E4F4E45); w.U16(64); w.U16(map[0]); w.U16(map[map.Count - 1]); w.U16(asc); w.U16(desc); w.U16(200); w.U16(asc); w.U16(-desc); w.U32(1); w.U32(0); w.U16(500); w.U16(700); w.U16(0); w.U16(32); w.U16(1); T["OS/2"] = w.A;
        var seg = new List<int[]>(); for (int k = 0; k < map.Count; k++) { if (seg.Count > 0 && seg[seg.Count - 1][1] == map[k] - 1) seg[seg.Count - 1][1] = map[k]; else seg.Add(new[] { (int)map[k], (int)map[k], k + 1 }); }
        int sc = seg.Count + 1, sr = 1, lg = 0; while (sr * 2 <= sc) { sr *= 2; lg++; } var m = new W(); m.U16(4); m.U16(16 + sc * 8); m.U16(0); m.U16(sc * 2); m.U16(sr * 2); m.U16(lg); m.U16((sc - sr) * 2); foreach (var s in seg) m.U16(s[1]); m.U16(0xffff); m.U16(0); foreach (var s in seg) m.U16(s[0]); m.U16(0xffff); foreach (var s in seg) m.U16(s[2] - s[0]); m.U16(1); for (int k = 0; k < sc; k++) m.U16(0);
        w = new W(); w.U16(0); w.U16(1); w.U16(3); w.U16(1); w.U32(12); w.s.Write(m.A, 0, m.A.Length); T["cmap"] = w.A;
        var str = new[] { "Noto fonts, Copyright Google and Adobe, SIL Open Font License 1.1", name, "Regular", name, name, "1.0", name.Replace(" ", "") }; w = new W(); w.U16(0); w.U16(str.Length); w.U16(6 + 12 * str.Length); int off = 0; for (int k = 0; k < str.Length; k++) { w.U16(3); w.U16(1); w.U16(0x409); w.U16(k); w.U16(str[k].Length * 2); w.U16(off); off += str[k].Length * 2; } foreach (var s in str) { var q = Encoding.BigEndianUnicode.GetBytes(s); w.s.Write(q, 0, q.Length); } T["name"] = w.A;
        w = new W(); w.U32(0x00030000); w.U32(0); w.U16(-75); w.U16(50); for (int k = 0; k < 5; k++) w.U32(0); T["post"] = w.A;
        var f2 = new W(); int nt = T.Count; sr = 1; lg = 0; while (sr * 2 <= nt) { sr *= 2; lg++; } f2.U32(0x00010000); f2.U16(nt); f2.U16(sr * 16); f2.U16(lg); f2.U16((nt - sr) * 16); int at = 12 + nt * 16; Func<byte[], uint> sum = d => { uint a = 0; for (int k = 0; k < d.Length; k += 4) { uint v = 0; for (int j = 0; j < 4; j++) v = v << 8 | (k + j < d.Length ? d[k + j] : (byte)0); a += v; } return a; }; int headAt = 0;
        foreach (var t in T) { foreach (char c in t.Key) f2.U8(c); f2.U32(sum(t.Value)); f2.U32(at); f2.U32(t.Value.Length); if (t.Key == "head") headAt = at; at += (t.Value.Length + 3) & ~3; } foreach (var t in T) { f2.s.Write(t.Value, 0, t.Value.Length); while (f2.s.Length % 4 != 0) f2.U8(0); }
        var file = f2.A; uint adj = 0xB1B0AFBA - sum(file); for (int j = 0; j < 4; j++) file[headAt + 8 + j] = (byte)(adj >> (24 - j * 8)); File.WriteAllBytes(path, file); return fn + " " + G + " glyphs " + file.Length / 1024 + " KB";
    }
    /// <summary>Big5 常用字 5401 個，玩家自己取名字時用得到。</summary>
    public static string Common() { var e = Encoding.GetEncoding(950); var b = new StringBuilder(); for (int h = 0xA1; h <= 0xC6; h++) for (int l = 0x40; l <= 0xFE; l++) { if (l > 0x7E && l < 0xA1) continue; if (h == 0xC6 && l > 0x7E) continue; var s = e.GetString(new[] { (byte)h, (byte)l }); if (s.Length == 1 && s[0] != '?' && s[0] < 0xE000) b.Append(s); } return b.ToString(); }
}
'@
Add-Type -TypeDefinition $code -Language CSharp
New-Item -ItemType Directory -Force $Out | Out-Null
$used = (Get-ChildItem "$Src\*.cs" | ForEach-Object { [IO.File]::ReadAllText($_.FullName) }) -join ''
$ascii = -join (32..126 | ForEach-Object { [char]$_ })
$out1 = Join-Path (Resolve-Path $Out).Path 'Sans.ttf'; $out2 = Join-Path (Resolve-Path $Out).Path 'Serif.ttf'
[FontMaker]::Make('Noto Sans TC', 500, $ascii + $used + [FontMaker]::Common(), 'Minguo Sans', $out1)
[FontMaker]::Make('Noto Serif TC', 700, $ascii + $used + [FontMaker]::Common(), 'Minguo Serif', $out2)
# 歐洲語言：拉丁字母、重音字母、俄文，加上程式裡用到的中文（徽章）
$eu = -join ((0xA0..0x17F) + (0x401, 0x451) + (0x410..0x44F) + (0x2013, 0x2014, 0x2018, 0x2019, 0x201A, 0x201C, 0x201D, 0x201E, 0x2022, 0x2116, 0x2026, 0x202F, 0xAB, 0xBB) | ForEach-Object { [char]$_ })
[FontMaker]::Make('Noto Sans TC', 500, $ascii + $eu + $used, 'Minguo Eu', (Join-Path (Resolve-Path $Out).Path 'Eu.ttf'))
[FontMaker]::Make('Noto Serif TC', 700, $ascii + $eu + $used, 'Minguo Eu Title', (Join-Path (Resolve-Path $Out).Path 'EuTitle.ttf'))
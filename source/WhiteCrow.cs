// White Crow 7: every mouse pointer is a white crow, and the tip of his beak is the click point.
//   moving slowly   -> walks there
//   moving normally -> flies, body turned towards where you are going, wings beating as often as a real crow's
//   clicking        -> in the air he pecks without landing; on foot he bows and pecks
//   dragging        -> grabs the thing and flies off with it: in his feet, or in his beak (tray menu)
//   other pointers  -> holds up a small sign, clock or magnifying glass: in his wing when he sits, in his foot when he flies; some have a pose of their own
//   little extras   -> holds up a sign for what a drop will do, is happy after one, pulls window edges, gets tired, loses a feather (each can be switched off)
//   over text       -> lands, sits perfectly still, and pecks the ground when you click to start typing
//   left alone      -> after a random while he strolls about, and now and then does one of 23 things (sprites/acts.txt); always comes back to the point
// Nothing is installed: Windows' own pointer files and settings are left alone, and the normal pointers return on exit.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("White Crow")]
[assembly: AssemblyVersion("7.3.0.0")]

static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct CURSORINFO { public int cbSize, flags; public IntPtr hCursor; public POINT pt; }
    [StructLayout(LayoutKind.Sequential)] public struct ICONINFO { public bool fIcon; public int xHotspot, yHotspot; public IntPtr hbmMask, hbmColor; }
    [StructLayout(LayoutKind.Sequential)] public struct BITMAPINFOHEADER
    { public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPels, biYPels, biClrUsed, biClrImportant; }
    [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CURSORINFO i);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SetSystemCursor(IntPtr cursor, uint id);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SystemParametersInfo(uint action, uint p, IntPtr v, uint ini);
    [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr CreateIconIndirect(ref ICONINFO i);
    [DllImport("user32.dll")] public static extern IntPtr CopyIcon(IntPtr c);
    [DllImport("user32.dll")] public static extern bool DestroyCursor(IntPtr c);
    [DllImport("user32.dll")] public static extern IntPtr LoadCursor(IntPtr inst, int id);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER h, uint usage, out IntPtr bits, IntPtr sec, uint off);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateBitmap(int w, int h, uint planes, uint bpp, byte[] bits);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool GdiFlush();
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLEND { public byte Op, Flags, Alpha, Format; }
    [DllImport("user32.dll", SetLastError = true)] public static extern bool UpdateLayeredWindow(IntPtr w, IntPtr screen, ref POINT at, ref SIZE size, IntPtr dc, ref POINT from, int key, ref BLEND b, int flags);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] public struct ICONINFOEX { public int cb; public bool icon; public int hx, hy; public IntPtr mask, color; public ushort id; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string module; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string name; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetIconInfoExW(IntPtr c, ref ICONINFOEX i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowW(string cls, string title);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr w, uint which);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessageTimeoutW(IntPtr w, uint msg, IntPtr a, IntPtr b, uint flags, uint ms, out IntPtr answer);
    [DllImport("user32.dll")] public static extern bool GetIconInfo(IntPtr c, out ICONINFO i);
    [DllImport("user32.dll")] public static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int w, int h, uint step, IntPtr brush, uint flags);
    [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint ms);
    [DllImport("Magnification.dll")] public static extern bool MagInitialize();
    [DllImport("Magnification.dll")] public static extern bool MagUninitialize();
    [DllImport("Magnification.dll")] public static extern bool MagShowSystemCursor(bool show);
    /// Every pointer Windows has, and what it says. The first three are the everyday ones.
    public static readonly int[] Ids = { 32512, 32513, 32649, 32514, 32650, 32515, 32516, 32631, 32642, 32643, 32644, 32645, 32646, 32648, 32651, 32671, 32672 };
    public static readonly Under[] Says = { Under.Plain, Under.Text, Under.Link, Under.Busy, Under.Work, Under.Cross, Under.Up, Under.Pen, Under.Size, Under.Size, Under.Size, Under.Size, Under.Move, Under.No, Under.Help, Under.Pin, Under.Person };
    public static readonly string[] Ways = { "", "", "", "", "", "", "", "", "nwse", "nesw", "we", "ns", "", "", "", "", "" };
    public static void RestoreAll() { SystemParametersInfo(0x57 /* SPI_SETCURSORS */, 0, IntPtr.Zero, 0); }
}

/// One drawn pose. OX,OY = image corner, BX,BY = beak tip, HX,HY = where a sign is held, EX,EY = where sweat shows; all measured from the pose's origin. Drawn facing left.
class Sprite { public int W, H, OX, OY, BX, BY, HX, HY, EX, EY; public int[] Px; }

class Sprites
{
    public readonly Dictionary<string, Sprite> All = new Dictionary<string, Sprite>();
    public readonly double Scale; public readonly int Pointer;
    public Sprite this[string n] { get { return All[n]; } }

    public Sprites(int pointer)
    {
        Pointer = pointer; Scale = pointer / 32.0;
        int[] have = { 32, 48, 64, 96, 128 }; int pick = 128;
        foreach (int h in have) if (h >= pointer) { pick = h; break; }
        double k = (double)pointer / pick;
        using (Stream ps = Open(pick + ".png")) using (Bitmap sheet = new Bitmap(ps)) using (StreamReader r = new StreamReader(Open(pick + ".txt")))
            for (string line; (line = r.ReadLine()) != null; )
            {
                string[] f = line.Split(' '); int[] v = new int[12]; for (int i = 0; i < 12; i++) v[i] = int.Parse(f[i + 1]);
                Rectangle src = new Rectangle(v[0], v[1], v[2], v[3]); Sprite s = new Sprite();
                s.W = v[2]; s.H = v[3]; s.OX = v[4]; s.OY = v[5]; s.BX = v[6]; s.BY = v[7]; s.HX = (int)(v[8] * k); s.HY = (int)(v[9] * k); s.EX = (int)(v[10] * k); s.EY = (int)(v[11] * k);
                if (k == 1) s.Px = Read(sheet, src);
                else
                {
                    s.OX = (int)Math.Floor(s.OX * k); s.OY = (int)Math.Floor(s.OY * k); s.BX = (int)Math.Round(s.BX * k); s.BY = (int)Math.Round(s.BY * k);
                    s.W = (int)Math.Ceiling(s.W * k) + 1; s.H = (int)Math.Ceiling(s.H * k) + 1;
                    using (Bitmap b = new Bitmap(s.W, s.H, PixelFormat.Format32bppArgb))
                    {
                        using (Graphics g = Graphics.FromImage(b))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(sheet, new RectangleF((float)(v[4] * k - s.OX), (float)(v[5] * k - s.OY), (float)(v[2] * k), (float)(v[3] * k)), src, GraphicsUnit.Pixel);
                        }
                        s.Px = Read(b, new Rectangle(0, 0, s.W, s.H));
                    }
                }
                All[f[0]] = s;
            }
    }
    public static Stream Open(string n) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(n); }
    static int[] Read(Bitmap b, Rectangle r)
    {
        BitmapData d = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); int[] px = new int[r.Width * r.Height];
        for (int y = 0; y < r.Height; y++) Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), px, y * r.Width, r.Width);
        b.UnlockBits(d); return px;
    }
    /// Size of the pointer chosen in Windows settings.
    public static int WantedPointer()
    {
        int size = Native.GetSystemMetrics(13 /* SM_CXCURSOR */);
        try { size = Math.Max(size, Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Cursors", "CursorBaseSize", 32))); } catch { }
        return Math.Max(32, Math.Min(256, size));
    }
}

/// What to show: a pose, which way it faces, and where its origin sits relative to the click point.
struct Look
{
    public string Sprite; public bool Right; public int X, Y; public string Tool, Drop; public int SX, SY, DX, DY;                     // Tool: what he holds (a sign, a magnifying glass), drawn behind him; Drop: sweat
    public Look(string s, bool right, int x, int y) { Sprite = s; Right = right; X = x; Y = y; Tool = Drop = null; SX = SY = DX = DY = 0; }
    public bool Same(Look o) { return Sprite == o.Sprite && Right == o.Right && X == o.X && Y == o.Y && Tool == o.Tool && Drop == o.Drop && SX == o.SX && SY == o.SY && DX == o.DX && DY == o.DY; }
    public override string ToString() { return Sprite + (Right ? ">" : "<") + X + "," + Y + (Tool == null ? "" : " " + Tool + SX + "," + SY) + (Drop == null ? "" : " " + Drop + DX + "," + DY); }
}

/// What the pointer is over, judged by the pointer Windows or the app wants to show. Size = a window edge, Move = the four-way arrow, No = "not allowed", Zoom = a magnifying glass, Grab = an open or closed hand,
/// Pan = scrolling with the wheel button, Busy = wait, Work = busy in the background, Cross = precision, Other = an app's own pointer he does not know (a brush, a drag sign), Hidden = none.
enum Under { Plain, Text, Link, Size, Move, No, Other, Hidden, Zoom, Busy, Work, Cross, Up, Pen, Help, Pin, Person, Grab, Copy, Alias, Menu, Pan }
/// What that magnifying glass has in it.
enum Glass { None, Empty, In, Out }
/// What would happen if the dragged thing were dropped here. None = nothing is being dragged between windows.
enum Sign { None, Move, Copy, No }

/// The crow's mind. It only sees numbers (pointer position, buttons, time), so it can be tested without a mouse.
class Crow
{
    public enum Mode { Sit, Walk, Fly, Land, Peck, AirPeck, Carry }
    struct Step { public string Sprite; public int Ms; public double X, Up; public bool Right; }
    // Carrion crows filmed in flight beat their wings 3.7 to 4 times a second; about 3.9 is given as typical for crows.
    public const double Wingbeats = 3.9;
    const double TakeOffBoost = .25;                                    // birds beat fastest on the first beats after take-off
    public const double FlyPace = 240, SlowPace = 130;                  // mouse speed in pixels a second
    const double LoadBoost = .15;                                       // and work harder with something to carry (estimate)
    const int GrabPx = 5, GrabMs = 140, OpenMs = 80, DropMs = 110;                   // held longer than a click and pulled along = a grab
    const double TiredMs = 4000;                                        // carried through the air this long before it starts to show, and as long again until he is worn out
    const int StillMs = 140, LandMs = 100, TapMs = 90, HoverMs = 900, HoverLinkMs = 2500, SeatMs = 260, SlowMs = 600;
    static readonly Under[] Leave = { Under.Text, Under.Other, Under.Hidden, Under.Zoom, Under.Cross, Under.Pen, Under.No, Under.Pan };      // holding the button here is not picking something up

    readonly Sprites art; readonly Random dice; readonly Sprite sit, bow;
    readonly Queue<Step> script = new Queue<Step>(); Step step; long stepEnd; bool acting;
    int lx, ly, ax, ay, gx, gy; bool started, mayGrab, onText, aloft, joy, pulling, upDown, hang, top; long last, lastMove, t0, released, nextAct, hoverFrom, airSince;
    double vx, vy, vside, swing, swingSpeed, pace, drift, slow, beat, gait, angle = 180;          // angle in degrees: 0 = right, 90 = up
    public Mode State = Mode.Sit; public bool Right; public bool Acting { get { return acting; } }
    public bool Beak;                                                   // carry with the beak instead of the feet
    public bool GrabButton = true;                                      // left or right button (the middle one scrolls)
    public bool Signs, Happy, Stretch, Tires, Feathers;                  // the little extras
    public string Way = ""; Under over; long since;                       // which way an edge or a scroll goes (compass: n, ns, nwse ...); what he is over, and since when
    public Glass Glass; public bool Top;                                // what is in the app's magnifying glass; whether the window edge under the pointer is the top one
    public Sign Sign; public bool UpDown;                               // what a drop would do now; whether the window edge under the pointer moves up and down
    public int Shed;                                                    // feathers lost so far
    Sign lastSign; double noFor, copyFor, airFor, driftY; readonly Shake sideways = new Shake(), upward = new Shake();
    public bool Carrying { get { return State == Mode.Carry; } }

    public Crow(Sprites sprites, int seed) { art = sprites; dice = new Random(seed); sit = art["sit"]; bow = art["bow"]; }

    // The beak tip on the click point / standing on the ground line under the resting crow
    Look Pin(string n) { Sprite s = art[n]; return new Look(n, Right, Right ? s.BX : -s.BX, -s.BY); }
    Look Stand(string n, double x, bool right, double up) { return new Look(n, right, (int)Math.Round(x), -sit.BY - (int)Math.Round(up)); }
    /// Body stays where it was during the strike, so only the head draws back.
    Look Back(string n, string strike) { Sprite s = art[strike]; return new Look(n, Right, Right ? s.BX : -s.BX, -s.BY); }
    double Home(bool right) { return right ? sit.BX : -sit.BX; }
    bool Left(int x, int y, double px) { double dx = x - ax, dy = y - ay; return dx * dx + dy * dy > px * px; }

    public Look Update(int x, int y, bool down, bool pressed, Under under, bool visible, long now)
    {
        if (!started) { started = true; lx = ax = x; ly = ay = y; last = lastMove = now; nextAct = now + 2500; }
        double dt = Math.Max(1, now - last), dx = x - lx, dy = y - ly, fade = Math.Exp(-dt / 60), hold = Math.Exp(-dt / 45); bool moved = dx != 0 || dy != 0;
        vx = vx * fade + dx; vy = vy * fade + dy; drift = Math.Max(-5, Math.Min(5, drift + dx)); driftY = Math.Max(-5, Math.Min(5, driftY + dy));
        pace = pace * hold + Math.Sqrt(dx * dx + dy * dy) * 1000 / dt * (1 - hold);
        vside = vside * hold + dx * 1000 / dt * (1 - hold);
        lx = x; ly = y; last = now; if (moved) lastMove = now; if (under != over) { over = under; since = now; }
        bool quick = pace > FlyPace, still = now - lastMove >= StillMs, text = under == Under.Text;

        if (pressed)
        {
            // In the air he pecks in the air. Text is different: there he always comes down and pecks the ground.
            bool air = !text && (State == Mode.Fly || State == Mode.Land || State == Mode.AirPeck || (State == Mode.Carry && (aloft || !Beak)));
            gx = x; gy = y; mayGrab = Array.IndexOf(Leave, under) < 0; onText = text;
            State = air ? Mode.AirPeck : Mode.Peck; t0 = now; released = -1; Stop(now); pulling = false;
            if (under == Under.Grab && GrabButton) { aloft = air; State = Mode.Carry; Pick(now); if (!aloft) angle = Right ? 0 : 180; }                       // a hand: he takes hold at once
            if (Stretch && under == Under.Size && GrabButton) { State = Mode.Carry; Pick(now); pulling = true; upDown = UpDown; top = Top; hang = false; }      // a window edge: always a pull, never a peck
        }
        if ((State == Mode.Peck || State == Mode.AirPeck) && released < 0 && down && GrabButton
            && ((mayGrab && now - t0 >= GrabMs && Pulled(x, y) > GrabPx) || ((mayGrab || onText) && under == Under.Other && Pulled(x, y) >= 3)))      // a drag sign: grab at once
        {
            aloft = quick || State == Mode.AirPeck; State = Mode.Carry; Pick(now); if (!aloft) angle = Right ? 0 : 180;
        }
        switch (State)
        {
            case Mode.Carry:
                if (released < 0 && !down) released = now;
                if (released < 0) { lastSign = Sign; break; }
                if (pulling && !top) Settle(x, y, now);
                else if (!pulling && Happy && !text && (lastSign == Sign.Move || lastSign == Sign.Copy) && (Beak || now - released >= DropMs)) Cheer(x, y, now);
                else if (Beak && !aloft && !pulling) Settle(x, y, now);
                else if ((Beak && !pulling) || now - released >= DropMs)
                {
                    if (!Beak || pulling) angle = Right ? -50 : 230;                // he was above it: dip the beak to the point, then level out
                    State = Mode.Fly; hoverFrom = now; slow = 0;
                }
                break;
            case Mode.AirPeck:
                if (released < 0) { if (!down && now - t0 >= TapMs) released = now; }
                else if (now - released >= 170) { State = Mode.Fly; hoverFrom = now; slow = 0; }
                break;
            case Mode.Peck:
                if (released < 0)
                {
                    ax = x; ay = y;
                    if (!down && now - t0 >= TapMs) released = now;
                }
                else if (Left(x, y, 3 * art.Scale)) Go(quick, now);
                else if (now - released >= 240) Settle(x, y, now);
                break;
            case Mode.Sit:
                if (joy && !Left(x, y, 12 * art.Scale)) break;           // too happy to mind a small nudge
                if (moved && acting) { Stop(now); ax = x; ay = y; if (quick) { TakeOff(now); break; } }      // back to the point at once
                if (Left(x, y, 3 * art.Scale)) Go(quick, now);
                else if (now - lastMove > 250) { ax = x; ay = y; }
                break;
            case Mode.Walk: if (quick) TakeOff(now); else if (still) Settle(x, y, now); break;
            case Mode.Fly:
                if (still)
                {
                    // Hover for a moment, ready to peck. Over text he comes straight down.
                    int wait = text ? 0 : under == Under.Link ? HoverLinkMs : under == Under.Plain || under == Under.Other || under == Under.Hidden ? HoverMs : SeatMs;
                    if (now - Math.Max(lastMove, hoverFrom) >= wait) Down(now);
                }
                else if (pace >= SlowPace) slow = 0;
                else if ((slow += dt) >= SlowMs) Down(now);              // a long slow stretch: walk the rest
                break;
            case Mode.Land: if (quick) TakeOff(now); else if (now - t0 >= LandMs) { if (still) Settle(x, y, now); else Go(false, now); } break;
        }

        if (State == Mode.Carry) return Haul(dt, quick, still, now);
        return Dress(Bare(dt, still, text || !visible || down || (under != Under.Plain && under != Under.Link), now), down, still, now);
    }
    Look Bare(double dt, bool still, bool quiet, long now)
    {
        if (State == Mode.Fly || State == Mode.AirPeck)
        {
            double early = Math.Max(0, 1 - (now - airSince) / 1000.0);
            beat = (beat + dt / 1000 * Wingbeats * (1 + TakeOffBoost * early)) % 1; Turn(dt, still, 20);
        }
        if (State == Mode.AirPeck)
        {
            long r = released < 0 ? -1 : now - released;
            if (r < 0) return Pin(AirPose(now - t0 < 140 ? "hit" : "jab"));
            return r >= 55 && r < 120 ? Pin(AirPose("hit")) : Back(AirPose("coil"), AirPose("jab"));
        }
        if (State == Mode.Peck)
        {
            if (released < 0) return now - t0 < 30 ? Pin("bow1") : Pin(now - t0 < 170 ? "strike" : "bow");
            long r = now - released;                                    // one more nibble, feet staying where they are
            if (r < 60 || (r >= 130 && r < 180)) return Back("lift", "bow");
            return Pin(r < 130 ? "strike" : "bow1");
        }
        if (State == Mode.Walk)
        {
            if (drift >= 4) Right = true; else if (drift <= -4) Right = false;
            gait = (gait + dt / 1000 * (1.3 + 2.2 * Math.Min(1, pace / (FlyPace)))) % 1;     // quicker steps when you hurry him
            return Pin("walk" + (int)(gait * 8));
        }
        if (State == Mode.Fly) return Pin(AirPose("fly"));
        if (State == Mode.Land) return Pin("land");
        return Antics(quiet, now);
    }
    void Go(bool quick, long now) { if (quick) TakeOff(now); else { State = Mode.Walk; acting = false; script.Clear(); } }
    void TakeOff(long now) { State = Mode.Fly; angle = Right ? 0 : 180; airSince = hoverFrom = now; slow = beat = 0; acting = false; script.Clear(); }
    void Down(long now) { State = Mode.Land; t0 = now; }
    void Settle(int x, int y, long now) { State = Mode.Sit; ax = x; ay = y; Stop(now); }
    void Stop(long now) { script.Clear(); acting = joy = false; double u = dice.NextDouble(); nextAct = now + 2500 + (int)(9500 * u * u); }

    double Pulled(int x, int y) { return Math.Sqrt((x - gx) * (x - gx) + (y - gy) * (y - gy)); }
    // ---- carrying
    void Pick(long now) { t0 = airSince = now; slow = swing = swingSpeed = noFor = copyFor = airFor = drift = driftY = 0; lastSign = Sign.None; sideways.Reset(lx); upward.Reset(ly); }
    Look Haul(double dt, bool quick, bool still, long now)
    {
        if (pulling) return top ? Hoist(dt, still, now) : Strain(dt, still);
        if (Feathers && released < 0 && (sideways.Seen(lx, now) | upward.Seen(ly, now))) Shed++;
        // A long carry through the air wears him out; walking with it lets him recover.
        bool flying = aloft || !Beak; airFor = flying && Tires ? airFor + dt : Math.Max(0, airFor - 2 * dt); double tired = Math.Max(0, Math.Min(1, (airFor - TiredMs) / TiredMs));
        beat = (beat + dt / 1000 * Wingbeats * (1 + LoadBoost + .55 * tired)) % 1;
        bool holding = released < 0; noFor = Signs && holding && Sign == Sign.No && pace < 420 ? noFor + dt : 0; copyFor = Signs && holding && Sign == Sign.Copy ? copyFor + dt : 0;
        return Extras(Beak ? InBeak(dt, quick, still, tired) : InFeet(dt, still, now, tired), tired, now);
    }
    Look Extras(Look l, double tired, long now)
    {
        Sprite s = art[l.Sprite]; int side = l.Right ? -1 : 1;
        if (copyFor >= 40 || noFor >= 90)                               // a little road sign in whatever he has free: his foot, his beak, or tucked under a wing. Red is waved from side to side
        {
            string where = Kind(l.Sprite) == "jab" ? l.Sprite.Substring(3, l.Sprite.IndexOf('_') - 3) : l.Sprite.StartsWith("tug") ? "back" : "beak";
            l.Tool = (noFor > 0 ? "signno" + new int[] { 0, 1, 2, 1 }[(int)(noFor - 90) / 95 % 4] : "signplus0") + "_" + where; l.SX = l.X + side * s.HX; l.SY = l.Y + s.HY;
        }
        long q = now % 1000; if (tired > .3 && q < 390) { l.Drop = "sweat" + q / 130; l.DX = l.X + side * s.EX; l.DY = l.Y + s.EY; }
        return l;
    }
    static string Kind(string pose) { int n = 0; while (n < pose.Length && char.IsLetter(pose[n])) n++; return pose.Substring(0, n); }
    Look InBeak(double dt, bool quick, bool still, double tired)
    {
        if (quick) { if (!aloft) { aloft = true; angle = Right ? 0 : 180; } slow = 0; }
        else if (aloft && pace < SlowPace && (slow += dt) >= SlowMs) { aloft = false; drift = 0; }
        if (aloft) { Turn(dt, still, 10); return Pin(AirPose("jab", 32 * tired)); }                      // tired: his body hangs lower and lower under the beak
        if (drift >= 4) Right = false; else if (drift <= -4) Right = true;                               // tugs it along walking backwards
        if (!still) gait = (gait + dt / 1000 * (1.2 + 1.8 * Math.Min(1, pace / FlyPace))) % 1;
        return Pin("tug" + (int)(gait * 8));
    }
    Look InFeet(double dt, bool still, long now, double tired)
    {
        Turn(dt, still, 0);
        // The load hangs like a pendulum: it trails behind at speed and swings on when he stops.
        double want = -36 * Math.Max(-1, Math.Min(1, vside / 1400)), w0 = 2 * Math.PI * 1.5, t = Math.Min(dt, 40) / 1000;
        for (int i = 0; i < 4; i++) { swingSpeed += (w0 * w0 * (want - swing) - 2 * .28 * w0 * swingSpeed) * t / 4; swing += swingSpeed * t / 4; }
        int f = (int)(beat * 8) % 8; if (released >= 0 || now - t0 < OpenMs) return Pin("open_" + f);
        double a = angle * Math.PI / 180, climb = Math.Atan2(Math.Sin(a), Math.Abs(Math.Cos(a))) * 180 / Math.PI + 12 * tired;
        int tilt = (int)Math.Round((Math.Max(-40, Math.Min(40, climb)) + 40) / 20), lag = (int)Math.Round(Math.Max(-36, Math.Min(36, Right ? -swing : swing)) / 18) + 2;
        return tired > .5 ? Pin("weary" + tilt + Math.Max(1, Math.Min(3, lag)) + "_" + f) : Pin("carry" + tilt + lag + "_" + f);
    }
    /// The top edge of a window: his claws hook round it and he hauls it up from above, or pushes it down.
    Look Hoist(double dt, bool still, long now)
    {
        beat = (beat + dt / 1000 * Wingbeats * (still ? 1 : 1.5)) % 1; if (drift >= 4) Right = true; else if (drift <= -4) Right = false; int f = (int)(beat * 8) % 8;
        if (released >= 0) return Pin("open_" + f);
        return Pin("hoist" + (still ? 0 : driftY < 0 ? 1 : 2) + "_" + f);
    }
    // ---- every other pointer: something in his hand, or a pose of its own
    /// What he holds up here, or null.
    string Held(long now)
    {
        long t = now - since;
        switch (over)
        {
            case Under.Zoom: return Glass == Glass.In ? "in0" : Glass == Glass.Out ? "out0" : "none0";
            case Under.Size: case Under.Pan: return Way == "" ? null : Way + "0";
            case Under.Move: return "move0"; case Under.Copy: return "plus0"; case Under.Alias: return "alias0"; case Under.Menu: return "menu0";
            case Under.Help: return "help0"; case Under.Pin: return "pin0"; case Under.Person: return "person0";
            case Under.No: t %= 3200; return "no" + (t < 1140 ? new int[] { 0, 1, 2, 1 }[t / 95 % 4] : 1);               // three waves, a rest, three waves
            case Under.Work: return "clock" + t / 160 % 8;
            case Under.Busy: t %= 2470; return "sand" + (t < 2200 ? t / 550 : 4 + (t - 2200) / 90);                       // runs through, then he turns it over
        }
        return null;
    }
    /// The picture is mirrored when he faces right; whatever has a direction must not be.
    static string Mirror(string held)
    {
        string k = held.Substring(0, held.Length - 1); int n = held[held.Length - 1] - '0';
        switch (k) { case "nwse": k = "nesw"; break; case "nesw": k = "nwse"; break; case "help": case "alias": k += "r"; break; case "clock": n = (8 - n) % 8; break;
            case "e": k = "w"; break; case "w": k = "e"; break; case "ne": k = "nw"; break; case "nw": k = "ne"; break; case "se": k = "sw"; break; case "sw": k = "se"; break; }
        return k + n;
    }
    Look Dress(Look l, bool down, bool still, long now)
    {
        if (acting) return l;
        string kind = Kind(l.Sprite), rest = l.Sprite.Substring(kind.Length), held = Held(now); bool air = kind == "fly" || kind == "hit" || kind == "jab" || kind == "coil", walk = kind == "walk", blink = (now - lastMove) % 3700 > 3560;
        if (held != null)
        {
            if (Right) held = Mirror(held); bool stoop = State == Mode.Peck;
            if (air) return Give(l, held + "_" + rest.Substring(0, rest.IndexOf('_')));
            if (stoop && over != Under.Zoom) return Give(l, held + "_back");
            return Give(Pin(stoop && Glass == Glass.In ? "holdin" : stoop && Glass == Glass.Out ? "holdout" : walk ? "holdwalk" + rest : blink ? "holdblink" : "hold"), held + "_hand");
        }
        switch (over)
        {
            case Under.Link: return l.Sprite == "sit" ? Pin("ready") : l;                                                // leans in: this can be pecked
            case Under.Up: return Pin(air ? kind + "12" + rest.Substring(rest.IndexOf('_')) : walk ? "skywalk" + rest : blink || State == Mode.Peck ? "skyblink" : "sky");
            case Under.Grab:
                if (air) { l.Tool = "talons" + (now - since) / 220 % 2 + "_" + rest.Substring(0, rest.IndexOf('_')); Sprite s = art[l.Sprite]; l.SX = l.X + (l.Right ? -s.HX : s.HX); l.SY = l.Y + s.HY; return l; }
                return l.Sprite == "sit" ? Pin("claw" + (now - since) / 380 % 2) : l;
            case Under.Cross:                                                   // the cross hairs are on the click point, one end of them in his beak
            {
                double a = Math.PI; if (air) { int h = int.Parse(rest.Substring(0, rest.IndexOf('_'))); a = (h * 15 - 90) * Math.PI / 180; if (!Right) a = Math.PI - a; l = Pin("fly" + rest); } else { if (Right) a = 0; l = Pin(walk ? l.Sprite : down || blink ? "blink" : "sit"); }
                l.X -= (int)Math.Round(8.2 * art.Scale * Math.Cos(a)); l.Y += (int)Math.Round(8.2 * art.Scale * Math.Sin(a)); l.Tool = "cross"; return l;
            }
            case Under.Pen:                                                     // writes with one of his own feathers: the nib is the click point
                if (air) l = Pin("fly" + Math.Max(5, Math.Min(8, int.Parse(rest.Substring(0, rest.IndexOf('_'))))) + rest.Substring(rest.IndexOf('_'))); else l = Pin(walk ? l.Sprite : blink ? "blink" : "sit");
                l.X += (int)Math.Round((Right ? -6 : 6) * art.Scale); l.Y -= (int)Math.Round(9 * art.Scale); l.Drop = "quill" + (down && !still ? now / 90 % 2 : 0); return l;
        }
        return l;
    }
    /// Puts a prop into his wing, his claw or on his back.
    Look Give(Look l, string held) { Sprite s = art[l.Sprite]; l.Tool = "sign" + held; l.SX = l.X + (l.Right ? -s.HX : s.HX); l.SY = l.Y + s.HY; return l; }
    /// A side or bottom edge: he digs in and pulls it backwards, lifts it, or hangs under it and flaps.
    Look Strain(double dt, bool still)
    {
        gait = (gait + dt / 1000 * (still ? .5 : .8 + 1.2 * Math.Min(1, pace / 400))) % 1; beat = (beat + dt / 1000 * Wingbeats * 1.5) % 1;
        if (drift >= 4) Right = false; else if (drift <= -4) Right = true;
        if (!upDown) return Pin("heave" + (int)(gait * 4));
        if (driftY >= 4) hang = true; else if (driftY <= -4) hang = false;
        return hang ? Pin("jab11_" + (int)(beat * 6) * 2) : Pin("lift" + (int)(gait * 4) + "up");
    }
    /// A good drop: down he comes, two hops, and a shake of the feathers.
    void Cheer(int x, int y, long now)
    {
        State = Mode.Sit; ax = x; ay = y; Stop(now); acting = joy = true; stepEnd = now; face = Right; px = Home(face); up = 0; Do("land", 90);
        for (int hop = 0; hop < 2; hop++) { Do("crouch", 60); foreach (double h in new double[] { 3, 5.5, 6.5, 5.5, 3 }) { up = h * art.Scale; Do("hop", 45); } up = 0; }
        Do("crouch", 70); for (int i = 0; i < 10; i++) { px = Home(face) + (i % 2 == 0 ? .8 : -.8) * art.Scale; Do("puff" + i % 2, 60); }
        px = Home(face); Do("sit", 260); Do("blink", 110); Do("sit", 200);
    }

    // ---- flying: swing the body round towards the direction of travel, and level out while hovering
    void Turn(double dt, bool hover, double level)
    {
        bool going = vx * vx + vy * vy > 4;
        if (going || hover)
        {
            double want = going ? Math.Atan2(-vy, vx) * 180 / Math.PI : Right ? level : 180 - level, max = (going ? 1.3 : .25) * dt;
            double diff = want - angle; diff -= 360 * Math.Round(diff / 360); angle += Math.Max(-max, Math.Min(max, diff));
        }
        double c = Math.Cos(angle * Math.PI / 180);
        if (c > .12) Right = true; else if (c < -.12) Right = false;    // no flickering between sides near vertical
    }
    string AirPose(string kind) { return AirPose(kind, 0); }
    string AirPose(string kind, double raise)
    {
        double a = angle * Math.PI / 180, climb = Math.Min(90, Math.Atan2(Math.Sin(a), Math.Abs(Math.Cos(a))) * 180 / Math.PI + raise); int f = (int)(beat * 12) % 12;
        return kind + (int)Math.Round((climb + 90) / 15) + "_" + (kind == "fly" ? f : f / 2 * 2);
    }

    // ---- left alone: a small random act, always ending with the beak back on the click point
    Look Antics(bool still, long now)
    {
        if (still) { if (acting) Stop(now); else nextAct = Math.Max(nextAct, now + 2500); return Pin("sit"); }
        if (!acting)
        {
            while (due.Count > 0 && !May[due.Peek()]) due.Dequeue();     // unticked while he was showing them
            if (due.Count > 0) nextAct = Math.Min(nextAct, Math.Max(lastMove + 700, ended + 500)); if (now < nextAct) return Pin("sit");
            Plan(); acting = true; stepEnd = now; 
        }
        while (now >= stepEnd)
        {
            if (script.Count == 0) { acting = joy = false; ended = now; nextAct = now + Pause(); return Pin("sit"); }
            step = script.Dequeue(); stepEnd += step.Ms; Right = step.Right;
        }
        return Stand(step.Sprite, step.X, step.Right, step.Up);
    }
    /// How long he sits before the next thing: 2 to 30 seconds, mostly short, now and then a long one.
    int Pause() { double u = dice.NextDouble(); return 2000 + (int)(4000 * dice.NextDouble() + 24000 * u * u * u); }
    long ended; double px, up; bool face, busy;                                              // where the plan has got to
    void Do(string s, int ms) { Step p; p.Sprite = s; p.Ms = ms; p.X = px; p.Up = up; p.Right = face; script.Enqueue(p); }
    void WalkTo(double target) { WalkTo(target, 80); }
    void WalkTo(double target, int ms)                                  // ms = time for one step: smaller is a brisker walk
    {
        double from = px, dist = Math.Abs(target - from); if (dist < 1) return;
        face = target > from; int n = Math.Max(2, (int)Math.Round(dist / (1.24 * art.Scale)));
        for (int i = 1; i <= n; i++) { px = from + (target - from) * i / n; Do("walk" + i % 8, ms); }
        Do("sit", 220);
    }
    void LookAround() { Do("up", 420); Do("sit", 200); Do("blink", 110); Do("sit", 380); Do("down", 420); Do("sit", 150); Do("blink", 110); Do("sit", 250); }
    /// A walk about with stops of any length: one to four stretches, each at its own pace, then back to the point.
    void Stroll()
    {
        double reach = 36 * art.Scale, spot; int legs = 1 + dice.Next(4);
        for (int i = 0; i < legs; i++)
        {
            do spot = (dice.NextDouble() * 2 - 1) * reach; while (Math.Abs(spot - px) < 8 * art.Scale);
            WalkTo(spot, dice.Next(62, 116)); double what = dice.NextDouble();
            if (what < .35) Do("sit", dice.Next(200, 1900));
            else if (what < .6) { Do(dice.Next(2) == 0 ? "up" : "down", dice.Next(300, 1000)); Do("sit", dice.Next(100, 500)); Do("blink", 110); }
            else if (what < .75) { face = !face; Do("sit", dice.Next(300, 1300)); }
            else if (what < .88) { Do("bow1", 90); Do("bow", 120); for (int k = dice.Next(1, 4); k > 0; k--) { Do("strike", 120); Do("lift", 110); } Do("bow1", 90); }
        }
        bool side = dice.NextDouble() < .5; WalkTo(Home(side), dice.Next(62, 116)); face = side; Do("sit", 200);
    }
    void EatWorm()
    {
        Do("down", 300); Do("bow1", 80); Do("bow", 120); Do("lift", 100); Do("strike", 120); Do("lift", 100); Do("strike", 140);
        Do("pull0", 170); for (int i = 0; i < 3; i++) { Do("pull1", 120); Do("pull2", 120); } Do("pull3", 190); Do("pop", 120);
        for (int i = 0; i < 3; i++) { Do("worm0", 130); Do("worm1", 130); }
        Do("gulp0", 160); Do("gulp1", 150); Do("gulp2", 280); Do("gulp3", 130); Do("sit", 200); Do("blink", 110); Do("sit", 350);
    }
    /// Which of the 23 things he may do (0 = worm hunting), and the ones waiting to be shown one after another.
    public readonly bool[] May = new bool[Act.All.Length]; readonly List<int> bag = new List<int>(); readonly Queue<int> due = new Queue<int>(); int doing = -1, before = -1;
    public int Doing { get { return acting ? doing : -1; } } public int Due { get { return due.Count; } }
    public void Parade() { due.Clear(); for (int i = 0; i < May.Length; i++) if (May[i]) due.Enqueue(i); nextAct = 0; }
    int Choose()                                                        // every one of them comes up once before any comes back
    {
        if (due.Count > 0) return due.Dequeue();
        bag.RemoveAll(delegate(int i) { return !May[i]; });
        if (bag.Count == 0) { for (int i = 0; i < May.Length; i++) if (May[i]) bag.Add(i); }
        if (bag.Count == 0) return -1;
        int k = dice.Next(bag.Count); if (bag[k] == before) k = (k + 1) % bag.Count; int pick = bag[k]; bag.RemoveAt(k); return before = pick;
    }
    void Play(int act)
    {
        if (act == 0) { EatWorm(); return; }
        double x0 = px, unit = .55245 * art.Scale; bool way = face;
        foreach (Act.Frame f in Act.All[act].Frames) { px = x0 + (way ? 1 : -1) * f.Along * unit; up = f.Up * unit; face = way != f.Back; Do(f.Pose, f.Ms); }
        px = x0; up = 0; face = way;
    }
    void Plan()
    {
        script.Clear(); up = 0; face = Right; px = Home(face); bool show = due.Count > 0;
        // He walks about more often than he does something, and hardly ever does two things in a row.
        if (!show && Array.IndexOf(May, true) >= 0 && dice.NextDouble() < (busy ? .85 : .55)) { busy = false; doing = -1; Stroll(); return; }
        doing = Choose(); busy = doing >= 0; if (doing < 0) { LookAround(); return; }
        double reach = 17 * art.Scale, spot; bool trip = !show && dice.NextDouble() < .35;
        if (trip) { do spot = (dice.NextDouble() * 2 - 1) * reach; while (Math.Abs(spot - px) < 8 * art.Scale); WalkTo(spot); }
        Play(doing); if (!show && dice.NextDouble() < .2) LookAround();
        if (trip) { bool side = dice.NextDouble() < .5; WalkTo(Home(side)); face = side; Do("sit", 200); }
    }
}

/// One of the things he does when left alone, as drawn and timed in acts.py.
class Act
{
    public struct Frame { public string Pose; public int Ms; public double Along, Up; public bool Back; }
    public string Key, Label; public Frame[] Frames;
    public static readonly Act[] All = Read();
    static Act[] Read()
    {
        List<Act> all = new List<Act>(); Act worm = new Act(); worm.Key = "worm"; worm.Label = "Digs up a worm and eats it"; worm.Frames = new Frame[0]; all.Add(worm); System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture;
        using (StreamReader r = new StreamReader(Sprites.Open("acts.txt"))) for (string line; (line = r.ReadLine()) != null; )
        {
            string[] p = line.Split('|'); Act a = new Act(); a.Key = p[0]; a.Label = p[1]; List<Frame> f = new List<Frame>();
            foreach (string q in p[2].Split(' ')) { string[] v = q.Split(','); Frame n; n.Pose = v[0]; n.Ms = int.Parse(v[1]); n.Along = double.Parse(v[2], c); n.Up = double.Parse(v[3], c); n.Back = v[4] == "1"; f.Add(n); }
            a.Frames = f.ToArray(); all.Add(a);
        }
        return all.ToArray();
    }
}

/// Notices shaking: quick strokes back and forth.
class Shake
{
    int edge, way; readonly List<long> turns = new List<long>(); long quiet;
    public void Reset(int at) { edge = at; way = 0; turns.Clear(); }
    public bool Seen(int at, long now)
    {
        if (way >= 0 && at > edge) { edge = at; if (way == 0) way = 1; } else if (way <= 0 && at < edge) { edge = at; if (way == 0) way = -1; }
        else if (Math.Abs(at - edge) >= 30) { way = at > edge ? 1 : -1; edge = at; turns.Add(now); }
        while (turns.Count > 0 && now - turns[0] > 900) turns.RemoveAt(0);
        if (turns.Count < 4 || now < quiet) return false;
        quiet = now + 350; turns.RemoveRange(0, 2); return true;
    }
}

/// A look painted on a square canvas that also contains the click point.
class Picture
{
    public readonly int Size = 64, HotX, HotY; public readonly int[] Px;
    public Picture(Sprites art, Look l)
    {
        List<Sprite> s = new List<Sprite>(); List<Point> at = new List<Point>(); Action<string, int, int> add = delegate(string n, int x, int y) { Sprite q = art[n]; s.Add(q); at.Add(new Point(x + (l.Right ? 1 - q.OX - q.W : q.OX), y + q.OY)); };      // seen from the click point
        if (l.Tool != null) add(l.Tool, l.SX, l.SY); add(l.Sprite, l.X, l.Y); if (l.Drop != null) add(l.Drop, l.DX, l.DY);
        int left = 0, top = 0, right = 1, bottom = 1; for (int i = 0; i < s.Count; i++) { left = Math.Min(left, at[i].X); top = Math.Min(top, at[i].Y); right = Math.Max(right, at[i].X + s[i].W); bottom = Math.Max(bottom, at[i].Y + s[i].H); }
        while (Size < Math.Max(right - left, bottom - top)) Size += 32;
        HotX = -left; HotY = -top; Px = new int[Size * Size];
        for (int i = 0; i < s.Count; i++) for (int y = 0; y < s[i].H; y++) for (int x = 0; x < s[i].W; x++)
        { int to = (at[i].Y - top + y) * Size + at[i].X - left + x; Px[to] = Over(s[i].Px[y * s[i].W + (l.Right ? s[i].W - 1 - x : x)], Px[to]); }
    }
    static int Over(int a, int b)
    {
        int aa = a >> 24 & 255, ba = b >> 24 & 255; if (aa == 255 || ba == 0) return a; if (aa == 0) return b;
        int under = ba * (255 - aa) / 255, all = aa + under, c = all << 24; for (int k = 0; k < 24; k += 8) c |= ((a >> k & 255) * aa + (b >> k & 255) * under) / all << k; return c;
    }
    public IntPtr ToBitmap()
    {
        Native.BITMAPINFOHEADER h = new Native.BITMAPINFOHEADER(); h.biSize = 40; h.biWidth = Size; h.biHeight = -Size; h.biPlanes = 1; h.biBitCount = 32; IntPtr bits;
        IntPtr b = Native.CreateDIBSection(IntPtr.Zero, ref h, 0, out bits, IntPtr.Zero, 0); Marshal.Copy(Px, 0, bits, Px.Length); return b;
    }
    public void Premultiply()
    {
        for (int i = 0; i < Px.Length; i++) { int p = Px[i], a = p >> 24 & 255; Px[i] = a << 24 | (p >> 16 & 255) * a / 255 << 16 | (p >> 8 & 255) * a / 255 << 8 | (p & 255) * a / 255; }
    }
}

/// A small see-through window that clicks and drops pass straight through.
class Layer : Form
{
    int raise; bool up;
    public Layer() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Size = new Size(1, 1); Location = new Point(-9000, -9000); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8 | 0x08000000; return p; } }   // layered, click-through, tool, topmost, never active
    public bool Draw(Picture p, int x, int y, int alpha)
    {
        if (!IsHandleCreated) CreateHandle();
        p.Premultiply(); IntPtr bmp = p.ToBitmap(), dc = Native.CreateCompatibleDC(IntPtr.Zero), old = Native.SelectObject(dc, bmp);
        Native.POINT at = new Native.POINT(), from = new Native.POINT(); at.X = x - p.HotX; at.Y = y - p.HotY; Native.SIZE size; size.W = size.H = p.Size;
        Native.BLEND b = new Native.BLEND(); b.Alpha = (byte)alpha; b.Format = 1;
        bool ok = Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref at, ref size, dc, ref from, 0, ref b, 2);
        Native.SelectObject(dc, old); Native.DeleteDC(dc); Native.DeleteObject(bmp);
        if (ok && (!up || raise++ % 8 == 0)) { up = true; Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10 | 0x40); }       // on top, also of the dragged picture
        return ok;
    }
    public void Away() { if (up) Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x1 | 0x2 | 0x4 | 0x10 | 0x80); up = false; }
}

/// Drag signs and the magnifying glasses of apps cannot be swapped like normal pointers.
/// While one of them is up it is hidden and the crow is painted in a layer instead.
class Ghost : Layer
{
    bool ready, on, owe; Point left;
    public bool On { get { return on; } }
    public void Prepare() { ready = Native.MagInitialize(); if (!IsHandleCreated) CreateHandle(); }      // slow the first time, so done before anything is dragged
    public bool Cover(Sprites art, Look l, int x, int y)
    {
        if (!ready && !(ready = Native.MagInitialize())) return false;
        bool ok = Draw(new Picture(art, l), x, y, 255);
        if (ok) owe = false; if (ok && !on) { ok = on = Native.MagShowSystemCursor(false); if (on) Native.timeBeginPeriod(1); else Away(); }
        return ok;
    }
    public void Uncover()
    {
        if (!on) return;
        on = false; Native.MagShowSystemCursor(true); owe = true; left = Cursor.Position;
        Native.timeEndPeriod(1); Away();
    }
    /// Only a move makes Windows draw the pointer again. If the hand is not moving anyway: one pixel and back.
    public void Wake()
    {
        if (!owe) return; owe = false; Point c = Cursor.Position; if (c != left) return;
        Cursor.Position = new Point(c.X > 0 ? c.X - 1 : c.X + 1, c.Y); Cursor.Position = c;
    }
    protected override void Dispose(bool all) { Uncover(); Wake(); if (ready) { Native.MagUninitialize(); ready = false; } base.Dispose(all); }
}

/// A lost feather: rocks from side to side as it sinks, and fades away.
class Plume : Layer
{
    public const int Life = 2800; readonly int x0, y0; readonly long born; readonly double way;
    public Plume(int x, int y, long now, bool right) { x0 = x; y0 = y; born = now; way = right ? 1 : -1; }
    public bool Fall(Sprites art, long now)
    {
        double t = (now - born) / 1000.0, swing = t * 3.4; if (now - born >= Life) return false;
        int k = ((int)Math.Round(swing / (2 * Math.PI) * 8) + 2) % 8;    // tips over furthest where it slides fastest
        return Draw(new Picture(art, new Look("feather" + k, way > 0, 0, 0)), x0 + (int)Math.Round(way * Math.Sin(swing) * 17 * art.Scale), y0 + (int)Math.Round(t * 40 * art.Scale), (int)Math.Max(0, Math.Min(255, (Life - (now - born)) * 255 / 800)));
    }
}

/// Puts it together: one call per tick.
class Director : IDisposable
{
    public readonly Sprites Art; public readonly Crow Crow; public readonly Stage Stage; readonly Ghost ghost = new Ghost(); readonly List<Plume> plumes = new List<Plume>(); Look shown; int shed; long until; public bool Zooms = true, All;
    public Director(int pointer, int seed) { Art = new Sprites(pointer); Stage = new Stage(Art); Crow = new Crow(Art, seed); ghost.Prepare(); }
    public bool Covering { get { return ghost.On; } } public int Falling { get { return plumes.Count; } }
    public void Refresh() { shown = new Look(); Stage.Stale(); }
    /// The lock screen or an administrator prompt is up: never leave the pointer hidden there.
    public void Yield() { if (!ghost.On) return; ghost.Uncover(); Refresh(); }
    public Look Frame(Mouse m, long now)
    {
        m.Zooms = Zooms; m.All = All; Under over = m.Over; bool after = now < until && !m.Down; if (after && over == Under.No) over = Under.Plain;      // Windows leaves the last drag sign up for a moment
        Crow.GrabButton = m.Grab; Crow.Sign = m.Sign; Crow.UpDown = m.Way == "ns"; Crow.Way = m.Way; Crow.Top = m.Top; Crow.Glass = m.Glass; ghost.Wake(); Look l = Crow.Update(m.X, m.Y, m.Down, m.Pressed, over, m.Visible || now < until, now); bool haul = Crow.Carrying; m.Dragging = haul && (Crow.Signs || Crow.Happy);
        if (Crow.Shed != shed) { shed = Crow.Shed; Sprite s = Art[l.Sprite]; if (plumes.Count < 8) plumes.Add(new Plume(m.X + l.X + (l.Right ? -s.HX : s.HX), m.Y + l.Y + s.HY, now, shed % 2 == 0)); }
        for (int i = plumes.Count - 1; i >= 0; i--) if (!plumes[i].Fall(Art, now)) { plumes[i].Dispose(); plumes.RemoveAt(i); }
        // After the drop Windows leaves its drag sign up for a moment: stay in charge until it is gone.
        if (Crow.Carrying) until = now + 1500; else if (after && (m.DragSign || m.Over == Under.No)) haul = true; else until = 0;
        // Pointers that belong to an app cannot be swapped like Windows' own: they are covered instead.
        if ((m.Own || haul && (m.Over == Under.Other || ghost.On)) && ghost.Cover(Art, l, m.X, m.Y)) { Refresh(); return l; }
        if (Stage.Show(l, m.Id, !l.Same(shown))) shown = l;
        ghost.Uncover(); return l;
    }
    public void Dispose() { ghost.Dispose(); foreach (Plume p in plumes) p.Dispose(); plumes.Clear(); Stage.Dispose(); }
}

/// Turns looks into real Windows pointers.
class Stage : IDisposable
{
    readonly Sprites art; readonly Dictionary<string, IntPtr> made = new Dictionary<string, IntPtr>(); long dots;                      // dots: how much picture is kept
    public Stage(Sprites a) { art = a; }
    public IntPtr Get(Look l)
    {
        IntPtr c; string key = l.ToString();
        if (made.TryGetValue(key, out c)) return c;
        if (made.Count >= 700 || dots > 16000000) Clear();
        return made[key] = Build(l);
    }
    IntPtr Build(Look l)
    {
        Picture p = new Picture(art, l); int size = p.Size; dots += size * size; Native.ICONINFO i = new Native.ICONINFO(); i.xHotspot = p.HotX; i.yHotspot = p.HotY;
        int stride = (size + 15) / 16 * 2; byte[] mask = new byte[stride * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) if ((p.Px[y * size + x] >> 24 & 255) == 0) mask[y * stride + (x >> 3)] |= (byte)(128 >> (x & 7));
        i.hbmColor = p.ToBitmap(); i.hbmMask = Native.CreateBitmap(size, size, 1, 1, mask);
        IntPtr c = Native.CreateIconIndirect(ref i); Native.DeleteObject(i.hbmColor); Native.DeleteObject(i.hbmMask); return c;
    }
    /// Shows the look. The pointer in use and the three everyday ones follow at once; the others take turns, so none of them is ever far behind. Windows takes ownership of each copy.
    public bool Show(Look l, int id, bool fresh)
    {
        IntPtr c = Get(l); if (c == IntPtr.Zero) return false; bool ok = true;
        if (fresh) { Stale(); for (int i = 0; i < Native.Ids.Length; i++) if (i < 3 || Native.Ids[i] == id) ok &= Set(i, Native.CopyIcon(c)); }
        if (turn++ % 2 == 0) for (int n = 0; n < old.Length; n++) { next = (next + 1) % old.Length; if (old[next]) { Set(next, Native.CopyIcon(c)); break; } }
        return ok;
    }
    readonly bool[] old = new bool[Native.Ids.Length]; int turn, next;
    public void Stale() { for (int i = 0; i < old.Length; i++) old[i] = true; }
    bool Set(int i, IntPtr c) { if (c != IntPtr.Zero && Native.SetSystemCursor(c, (uint)Native.Ids[i])) { old[i] = false; return true; } Native.DestroyCursor(c); return false; }
    public void Clear() { foreach (IntPtr c in made.Values) Native.DestroyCursor(c); made.Clear(); dots = 0; }
    public void Dispose() { Clear(); }
}

/// Reads the real mouse. Only the pointer's position, its shape and the mouse buttons; never the keyboard.
/// While he carries something it also reads the tiny icon in Windows' own "Copy to" label, 17 x 17 dots beside the pointer; nothing is kept.
class Mouse
{
    public int X, Y; public bool Down, Pressed, Grab, Visible; public Under Over; public Sign Sign; public bool Top, Dragging, DragSign, Own, Zooms = true, All; public string Way = ""; public int Id; public Glass Glass; bool ready; IntPtr seen; Glass seenGlass; Under seenKind; string seenWay; IntPtr shape; Sign shapeSign, label; int labelAt;
    public bool Read()
    {
        Native.CURSORINFO i = new Native.CURSORINFO(); i.cbSize = Marshal.SizeOf(i);
        if (!Native.GetCursorInfo(ref i)) return false;                 // e.g. while the lock screen is up
        X = i.pt.X; Y = i.pt.Y; Over = i.flags == 1 ? Under.Other : Under.Hidden; Visible = false;
        Way = ""; Id = 0; Own = false; if (i.flags == 1) for (int k = 0; k < Native.Ids.Length; k++) if (i.hCursor == Native.LoadCursor(IntPtr.Zero, Native.Ids[k])) { Id = Native.Ids[k]; Over = Native.Says[k]; Way = Native.Ways[k]; Visible = true; break; }
        DragSign = Over == Under.Other && OfShape(i.hCursor) != Sign.None; Glass = Glass.None;
        if (Over == Under.Other && !DragSign)                           // an app's own pointer: does he know it?
        {
            Look(i.hCursor); if (seenGlass != Glass.None && Zooms) { Over = Under.Zoom; Glass = seenGlass; } else if (seenGlass == Glass.None && seenKind != Under.Other) { Over = seenKind; Way = seenWay; } else if (All && seenGlass == Glass.None) Over = Under.Plain;
            Own = Visible = Over != Under.Other;
        }
        Sign = !Dragging ? Sign.None : Over == Under.No ? Sign.No : Over == Under.Other ? OfShape(i.hCursor) : OfLabel();
        bool down = false, tapped = false; Grab = false;
        foreach (int b in new int[] { 1, 2, 4 }) { int s = Native.GetAsyncKeyState(b); down |= (s & 0x8000) != 0; Grab |= b != 4 && (s & 0x8000) != 0; tapped |= (s & 1) != 0; }
        Pressed = ready && !Down && (down || tapped); if (Pressed && Over == Under.Size) Top = OnTop(); Down = down; ready = true; return true;
    }
    /// Asks the window which of its edges the pointer is on: 12, 13, 14 = top edge and top corners.
    bool OnTop()
    {
        Native.POINT p; p.X = X; p.Y = Y; IntPtr w = Native.WindowFromPoint(p), a; if (w == IntPtr.Zero) return false; w = Native.GetAncestor(w, 2);
        if (Native.SendMessageTimeoutW(w, 0x84, IntPtr.Zero, new IntPtr((Y & 0xFFFF) << 16 | X & 0xFFFF), 2, 40, out a) == IntPtr.Zero) return false;
        int part = a.ToInt32(); return part >= 12 && part <= 14;
    }
    /// Looks at the app's own pointer picture itself: is it a magnifying glass and what is in it, or one of the usual shapes that apps bring along (hands, splitters, scroll arrows)?
    void Look(IntPtr c)
    {
        if (c == seen) return; seen = c; seenGlass = Glass.None; seenKind = Under.Other; seenWay = ""; Native.ICONINFO i; if (!Native.GetIconInfo(c, out i)) return;
        try
        {
            int w, h; using (Bitmap m = Image.FromHbitmap(i.hbmMask)) { w = m.Width; h = i.hbmColor == IntPtr.Zero ? m.Height / 2 : m.Height; } if (w > 256 || h > 256 || w < 8 || h < 8) return;
            foreach (int cut in new int[] { 128, 190 }) foreach (Color bg in new Color[] { Color.White, Color.Black })      // dark lines, or light ones; then once more for faint thin ones
            {
                bool[,] ink = Ink(c, w, h, bg, cut); double gap = cut == 128 && bg == Color.White ? Known.Find(ink, ref seenKind, ref seenWay) : 1;
                if (seenKind == Under.Zoom) { seenKind = Under.Other; seenGlass = seenWay == "in" ? Glass.In : seenWay == "out" ? Glass.Out : Glass.Empty; return; }
                if (gap < .1) return; seenGlass = Magnifier(ink); if (seenGlass != Glass.None) return;
            }
        }
        catch (Exception x) { if (!(x is ExternalException || x is ArgumentException)) throw; }
        finally { Native.DeleteObject(i.hbmMask); Native.DeleteObject(i.hbmColor); }
    }
    public static bool[,] Ink(IntPtr c, int w, int h, Color bg, int cut)
    {
        Native.BITMAPINFOHEADER d = new Native.BITMAPINFOHEADER(); d.biSize = 40; d.biWidth = w; d.biHeight = -h; d.biPlanes = 1; d.biBitCount = 32; IntPtr bits, dc = Native.CreateCompatibleDC(IntPtr.Zero), bmp = Native.CreateDIBSection(IntPtr.Zero, ref d, 0, out bits, IntPtr.Zero, 0), old = Native.SelectObject(dc, bmp);
        int[] px = new int[w * h]; for (int i = 0; i < px.Length; i++) px[i] = bg.ToArgb() & 0xFFFFFF; Marshal.Copy(px, 0, bits, px.Length); Native.DrawIconEx(dc, 0, 0, c, w, h, 0, IntPtr.Zero, 3); Native.GdiFlush(); Marshal.Copy(bits, px, 0, px.Length);      // a real bitmap, so that pointers which invert what is below them show up too
        Native.SelectObject(dc, old); Native.DeleteDC(dc); Native.DeleteObject(bmp); bool[,] ink = new bool[w, h];
        for (int i = 0; i < px.Length; i++) { int p = px[i], lum = ((p >> 16 & 255) * 3 + (p >> 8 & 255) * 6 + (p & 255)) / 10; ink[i % w, i / w] = bg == Color.White ? lum < cut : lum > 255 - cut; } return ink;
    }
    /// A round, closed ring with a straight handle sticking out to one side, and inside it nothing, a bar or a cross.
    public static Glass Magnifier(bool[,] ink)
    {
        int w = ink.GetLength(0), h = ink.GetLength(1); int[,] part = new int[w, h]; int parts = 0, best = 0, size = 0; Queue<Point> todo = new Queue<Point>();
        Action<int, int, int> visit = delegate(int x, int y, int id) { if (x >= 0 && y >= 0 && x < w && y < h && !ink[x, y] && part[x, y] == 0) { part[x, y] = id; todo.Enqueue(new Point(x, y)); } };
        Func<int> spread = delegate { int n = 0; while (todo.Count > 0) { Point p = todo.Dequeue(); n++; int id = part[p.X, p.Y]; visit(p.X + 1, p.Y, id); visit(p.X - 1, p.Y, id); visit(p.X, p.Y + 1, id); visit(p.X, p.Y - 1, id); } return n; };
        parts = 1; for (int x = 0; x < w; x++) { visit(x, 0, 1); visit(x, h - 1, 1); } for (int y = 0; y < h; y++) { visit(0, y, 1); visit(w - 1, y, 1); } spread();      // 1 = outside
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (!ink[x, y] && part[x, y] == 0) { visit(x, y, ++parts); int n = spread(); if (n > size) { size = n; best = parts; } }
        if (best == 0) return Glass.None;
        int x0 = w, x1 = -1, y0 = h, y1 = -1; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (part[x, y] == best) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        double cx = (x0 + x1) / 2.0, cy = (y0 + y1) / 2.0, r = (x1 - x0 + y1 - y0 + 2) / 4.0; if (r < 3 || Math.Abs(x1 - x0 - y1 + y0) > Math.Max(1, r * .3)) return Glass.None;
        int all = 0, miss = 0, pane = 0, bar = 0, bx0 = w, bx1 = -1, by0 = h, by1 = -1;                                    // inside the ring: everything within its circle is pane or sign
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            double d = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)); if (d > r + .8 && part[x, y] == best) miss++; if (d > r * .86) continue; all++;
            if (part[x, y] == best) { pane++; continue; } if (d > r * .78) { if (!ink[x, y]) miss++; continue; } bar++; bx0 = Math.Min(bx0, x); bx1 = Math.Max(bx1, x); by0 = Math.Min(by0, y); by1 = Math.Max(by1, y);
        }
        if (miss > all * .06 || pane < all * .5) return Glass.None;
        double[] rim = new double[24]; List<double[]> marks = new List<double[]>();                            // how far the ink goes in each direction: the ring's own edge, and one handle beyond it
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (ink[x, y])
        { double dx = x - cx, dy = y - cy, d = Math.Sqrt(dx * dx + dy * dy); int at = ((int)Math.Floor(Math.Atan2(dy, dx) / Math.PI * 12) + 24) % 24; rim[at] = Math.Max(rim[at], d); marks.Add(new double[] { at, d }); }
        double[] sorted = (double[])rim.Clone(); Array.Sort(sorted); double edge = sorted[11], reach = sorted[23] - edge; if (edge > r * 2.2) return Glass.None;
        int[] far = new int[24]; int outside = 0, most = 0; foreach (double[] k in marks) if (k[1] > edge + Math.Max(1.2, r * .18)) { far[(int)k[0]]++; outside++; }
        for (int i = 0; i < 24; i++) most = Math.Max(most, far[i] + far[(i + 1) % 24] + far[(i + 2) % 24]);
        if (outside < 3 || most < outside * .9 || reach < r * .5) return Glass.None;
        if (bar < 3) return Glass.Empty;
        int bw = bx1 - bx0 + 1, bh = by1 - by0 + 1, inBox = 0, cross = 0; double mx = (bx0 + bx1) / 2.0, my = (by0 + by1) / 2.0, half = Math.Max(1, r * .24);
        for (int y = by0; y <= by1; y++) for (int x = bx0; x <= bx1; x++) if (ink[x, y]) { inBox++; if (Math.Abs(x - mx) <= half || Math.Abs(y - my) <= half) cross++; }
        if (bw >= r * .6 && bh <= Math.Max(2, bw * .5) && inBox >= bw * bh * .7) return Glass.Out;
        if (bw >= r * .6 && Math.Abs(bw - bh) <= Math.Max(1, r * .3) && cross >= inBox * .9 && inBox <= bw * bh * .8) return Glass.In;
        return Glass.Empty;
    }
    /// Windows' standard drag signs: 2 = move, 3 = copy, 4 = shortcut.
    Sign OfShape(IntPtr c)
    {
        if (c == shape) return shapeSign;
        Native.ICONINFOEX i = new Native.ICONINFOEX(); i.cb = Marshal.SizeOf(i); shape = c; shapeSign = Sign.None;
        if (Native.GetIconInfoExW(c, ref i)) { Native.DeleteObject(i.mask); Native.DeleteObject(i.color); if ((i.module ?? "").EndsWith("ole32.dll", StringComparison.OrdinalIgnoreCase)) shapeSign = i.id == 3 ? Sign.Copy : i.id == 2 || i.id == 4 ? Sign.Move : Sign.None; }
        return shapeSign;
    }
    /// Folders keep the plain arrow and put a label next to it: "+ Copy to ...", or an arrow and "Move to ...".
    Sign OfLabel()
    {
        IntPtr w = Native.FindWindowW("SysDragImage", null); if (w == IntPtr.Zero || !Native.IsWindowVisible(w)) return label = Sign.None;
        if (label != Sign.None && Environment.TickCount - labelAt < 90) return label;
        labelAt = Environment.TickCount; label = Sign.Move;
        using (Bitmap b = new Bitmap(1, 1)) using (Graphics g = Graphics.FromImage(b))
        {
            double k = g.DpiX / 96; int n = (int)Math.Round(17 * k);
            using (Bitmap p = new Bitmap(n, n, PixelFormat.Format32bppArgb)) { using (Graphics q = Graphics.FromImage(p)) try { q.CopyFromScreen(X + (int)Math.Round(13 * k), Y + (int)Math.Round(15 * k), 0, 0, p.Size); } catch (System.ComponentModel.Win32Exception) { return label; } if (IsPlus(p)) label = Sign.Copy; }
        }
        return label;
    }
    public static bool IsPlus(Bitmap b)
    {
        int n = b.Width; Func<int, int, int> lum = delegate(int x, int y) { Color c = b.GetPixel(x, y); return (c.R * 3 + c.G * 6 + c.B) / 10; };
        int back = lum(0, 0); if (Math.Abs(lum(n - 1, 0) - back) > 14 || Math.Abs(lum(0, n - 1) - back) > 14 || Math.Abs(lum(n - 1, n - 1) - back) > 14) return false;      // not on the plain label
        bool[,] ink = new bool[n, n]; int x0 = n, x1 = -1, y0 = n, y1 = -1, all = 0;
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (Math.Abs(lum(x, y) - back) > 50) { ink[x, y] = true; all++; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        int w = x1 - x0 + 1, h = y1 - y0 + 1; if (all == 0 || w < n * 2 / 5 || Math.Abs(w - h) > Math.Max(2, n / 8)) return false;
        double cx = (x0 + x1) / 2.0, cy = (y0 + y1) / 2.0, half = n / 14.0; int cross = 0, col = 0, row = 0;
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (ink[x, y] && (Math.Abs(x - cx) <= half || Math.Abs(y - cy) <= half)) cross++;
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (ink[x, y] && Math.Abs(x - cx) <= half) { col++; break; }
        for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) if (ink[x, y] && Math.Abs(y - cy) <= half) { row++; break; }
        return cross >= all * 9 / 10 && col >= h - 1 && row >= w - 1;                                      // nothing but one full upright and one full crossbar
    }
}

/// The usual pointer shapes that apps carry in their own files, each boiled down to a 12 x 12 pattern (sprites/known.txt).
class Known
{
    public const int N = 12; Under kind; string way; double wide; byte[] map; static readonly List<Known> all = Load();
    static List<Known> Load()
    {
        List<Known> l = new List<Known>(); using (Stream s = Sprites.Open("known.txt")) if (s != null) using (StreamReader r = new StreamReader(s)) for (string line; (line = r.ReadLine()) != null; )
        { string[] p = line.Split(' '); if (p.Length < 4) continue; Known k = new Known(); k.kind = (Under)Enum.Parse(typeof(Under), p[0]); k.way = p[1] == "-" ? "" : p[1]; k.wide = double.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture); k.map = new byte[N * N]; for (int i = 0; i < N * N; i++) k.map[i] = Convert.ToByte(p[3].Substring(i, 1), 16); l.Add(k); }
        return l;
    }
    /// How much of each cell of the picture is inked (0-15), and its width divided by its height. Null if there is next to nothing in it.
    public static byte[] Print(bool[,] ink, out double wide)
    {
        int w = ink.GetLength(0), h = ink.GetLength(1), x0 = w, x1 = -1, y0 = h, y1 = -1, dots = 0; wide = 0; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (ink[x, y]) { dots++; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        if (dots < 12) return null; double cw = (x1 - x0 + 1) / (double)N, ch = (y1 - y0 + 1) / (double)N; wide = cw / ch; double[] sum = new double[N * N];
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) if (ink[x, y]) for (int cy = (int)((y - y0) / ch); cy < N && cy * ch < y - y0 + 1; cy++) for (int cx = (int)((x - x0) / cw); cx < N && cx * cw < x - x0 + 1; cx++)
            sum[cy * N + cx] += Math.Max(0, Math.Min(x - x0 + 1, (cx + 1) * cw) - Math.Max(x - x0, cx * cw)) * Math.Max(0, Math.Min(y - y0 + 1, (cy + 1) * ch) - Math.Max(y - y0, cy * ch));
        byte[] p = new byte[N * N]; for (int i = 0; i < p.Length; i++) p[i] = (byte)Math.Min(15, Math.Round(sum[i] / (cw * ch) * 15)); return p;
    }
    public static double Gap(byte[] a, byte[] b) { double d = 0, s = 0; for (int i = 0; i < a.Length; i++) { d += Math.Abs(a[i] - b[i]); s += a[i] + b[i]; } return s == 0 ? 1 : d / s; }
    public const double Near = .2;
    public static double Find(bool[,] ink, ref Under kind, ref string way)
    {
        double wide, best = Near; byte[] p = Print(ink, out wide); if (p == null) return 1;
        foreach (Known k in all) if (Math.Abs(Math.Log(wide / k.wide)) < .2) { double g = Gap(p, k.map); if (g < best) { best = g; kind = k.kind; way = k.way; } }
        return best;
    }
}

class CrowApp : ApplicationContext, IMessageFilter
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "CrowPointer";      // the old name, so that "Start with Windows" from before still works
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Stopwatch clock = Stopwatch.StartNew(); readonly NotifyIcon tray = new NotifyIcon(); readonly EventWaitHandle quit; readonly Mouse mouse = new Mouse();
    Director show; long checkAt; bool paused, beak = true; readonly bool[] extra = { true, true, true, true, true, true, false }, may = new bool[Act.All.Length];
    static readonly string[] Keys = { "signs", "happy", "pull", "tired", "feather", "zoom", "unknown" };
    static readonly string[] Names = { "Holds up a sign: red for \"no\", green + for \"copy\"", "Hops and shakes his feathers after a drop", "Pulls window edges", "Gets tired on a long carry", "Loses a feather when you shake him", "Holds a magnifying glass for zooming", "Also replaces pointers he doesn't know (brushes, tools)" };
    static string Own { get { return typeof(CrowApp).Assembly.Location; } }      // not Application.ExecutablePath: that turns "%20" in a folder's name into a space
    static string SettingsFile { get { return Path.Combine(Path.GetDirectoryName(Own), "crow settings.txt"); } }
    void ReadSettings()
    {
        for (int i = 0; i < may.Length; i++) may[i] = true;
        try { if (File.Exists(SettingsFile)) foreach (string l in File.ReadAllLines(SettingsFile)) { string v = l.Trim(); if (v == "carry=feet") beak = false; for (int i = 0; i < Keys.Length; i++) if (v == Keys[i] + "=off") extra[i] = false; else if (v == Keys[i] + "=on") extra[i] = true; for (int i = 0; i < may.Length; i++) if (v == "idle." + Act.All[i].Key + "=off") may[i] = false; } }
        catch (Exception x) { if (!(x is IOException || x is UnauthorizedAccessException)) throw; }
    }
    void SaveSettings()
    {
        List<string> l = new List<string>(); l.Add("carry=" + (beak ? "beak" : "feet")); for (int i = 0; i < Keys.Length; i++) l.Add(Keys[i] + "=" + (extra[i] ? "on" : "off")); for (int i = 0; i < may.Length; i++) l.Add("idle." + Act.All[i].Key + "=" + (may[i] ? "on" : "off"));
        try { File.WriteAllLines(SettingsFile, l.ToArray()); } catch (Exception x) { if (!(x is IOException || x is UnauthorizedAccessException)) throw; }
    }
    void Apply() { Crow c = show.Crow; c.Beak = beak; c.Signs = extra[0]; c.Happy = extra[1]; c.Stretch = extra[2]; c.Tires = extra[3]; c.Feathers = extra[4]; show.Zooms = extra[5]; show.All = extra[6]; may.CopyTo(c.May, 0); }

    /// "Start with Windows" was switched on for a crow in another folder: from now on it starts this one.
    public static void Moved()
    {
        try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true)) { string own = "\"" + Own + "\""; if (k != null && k.GetValue(RunName) != null && !own.Equals(k.GetValue(RunName) as string, StringComparison.OrdinalIgnoreCase)) k.SetValue(RunName, own); } }
        catch (Exception x) { if (!(x is UnauthorizedAccessException || x is System.Security.SecurityException || x is IOException)) throw; }
    }
    public CrowApp(EventWaitHandle quitSignal)
    {
        quit = quitSignal; Native.RestoreAll();                          // clean start, even after a crash
        ReadSettings(); Load(Sprites.WantedPointer());
        ContextMenu menu = new ContextMenu();
        MenuItem pause = new MenuItem("Pause (normal pointer)"), auto = new MenuItem("Start with Windows"), exit = new MenuItem("Exit");
        pause.Click += delegate { paused = !paused; pause.Checked = paused; if (paused) { show.Dispose(); Native.RestoreAll(); } else Load(Sprites.WantedPointer()); };
        MenuItem carry = new MenuItem("Carry things with"), feet = new MenuItem("His feet"), bill = new MenuItem("His beak"); feet.RadioCheck = bill.RadioCheck = true; feet.Checked = !beak; bill.Checked = beak;
        EventHandler choose = delegate(object s, EventArgs e)
        {
            beak = s == bill; feet.Checked = !beak; bill.Checked = beak; Apply(); SaveSettings();
        };
        MenuItem extras = new MenuItem("Little extras"); Action ticks = delegate { for (int i = 0; i < Keys.Length; i++) extras.MenuItems[i].Checked = extra[i]; Apply(); SaveSettings(); };
        for (int i = 0; i < Keys.Length; i++) { int n = i; extras.MenuItems.Add(new MenuItem(Names[i], delegate { extra[n] = !extra[n]; ticks(); })); extras.MenuItems[i].Checked = extra[i]; }
        extras.MenuItems.Add("-"); extras.MenuItems.Add(new MenuItem("All on", delegate { for (int i = 0; i < Keys.Length - 1; i++) extra[i] = true; ticks(); })); extras.MenuItems.Add(new MenuItem("All off", delegate { for (int i = 0; i < Keys.Length; i++) extra[i] = false; ticks(); }));
        MenuItem idle = new MenuItem("When the mouse rests"); Action marks = delegate { for (int i = 0; i < may.Length; i++) idle.MenuItems[i + 2].Checked = may[i]; Apply(); SaveSettings(); };
        idle.MenuItems.Add(new MenuItem("Show me all of these now", delegate { show.Crow.Parade(); })); idle.MenuItems.Add("-");
        for (int i = 0; i < may.Length; i++) { int n = i; idle.MenuItems.Add(new MenuItem(Act.All[i].Label, delegate { may[n] = !may[n]; marks(); })); idle.MenuItems[i + 2].Checked = may[i]; }
        idle.MenuItems.Add("-"); idle.MenuItems.Add(new MenuItem("All on", delegate { for (int i = 0; i < may.Length; i++) may[i] = true; marks(); })); idle.MenuItems.Add(new MenuItem("All off", delegate { for (int i = 0; i < may.Length; i++) may[i] = false; marks(); }));
        feet.Click += choose; bill.Click += choose; carry.MenuItems.AddRange(new MenuItem[] { feet, bill });
        auto.Click += delegate
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                if (auto.Checked) k.DeleteValue(RunName, false); else k.SetValue(RunName, "\"" + Own + "\"");
        };
        menu.Popup += delegate { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) auto.Checked = k != null && k.GetValue(RunName) != null; };
        exit.Click += delegate { ExitThread(); };
        menu.MenuItems.AddRange(new MenuItem[] { idle, carry, extras, new MenuItem("-"), pause, auto, new MenuItem("-"), exit });
        using (Stream s = Sprites.Open("crow.ico")) tray.Icon = new Icon(s, SystemInformation.SmallIconSize);
        tray.Text = "White Crow"; tray.ContextMenu = menu; tray.Visible = true;
        timer.Interval = 15; timer.Tick += Tick; timer.Start(); Application.AddMessageFilter(this);
    }
    void Load(int pointer) { if (show != null) show.Dispose(); show = new Director(pointer, Environment.TickCount); Apply(); }
    void Tick(object s, EventArgs e)
    {
        if (quit.WaitOne(0)) { ExitThread(); return; }
        if (paused) return; if (!mouse.Read()) { show.Yield(); return; }
        long now = clock.ElapsedMilliseconds;
        if (now >= checkAt)                                             // follow size changes, and undo Windows putting its own pointers back
        {
            checkAt = now + 3000; int want = Sprites.WantedPointer();
            if (want != show.Art.Pointer) Load(want); else show.Refresh();
        }
        show.Frame(mouse, now);
        int pause = show.Covering ? 10 : 15; if (timer.Interval != pause) timer.Interval = pause;
    }
    /// Windows or another program asks him to close, for example "taskkill" without /f: only one of his hidden windows hears it, but it means all of him.
    public bool PreFilterMessage(ref Message m) { if (m.Msg != 0x10) return false; ExitThread(); return true; }
    protected override void ExitThreadCore() { Application.RemoveMessageFilter(this); timer.Stop(); tray.Visible = false; show.Dispose(); Native.RestoreAll(); base.ExitThreadCore(); }
}

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        Native.SetProcessDPIAware();
        string name = args.Length > 1 ? args[1] : "Quit"; bool stop = args.Length > 0 && args[0] == "--stop";
        bool first; EventWaitHandle quit = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\CrowPointer." + name, out first);      // the old name, so that an older crow makes room
        if (stop) { if (first) Native.RestoreAll(); else quit.Set(); return 0; }
        if (!first)                                                     // an older crow is out: let it land, then take over
        {
            quit.Set();
            for (int i = 0; i < 60; i++) { Thread.Sleep(50); if (quit.WaitOne(0)) quit.Set(); else break; }
            quit.Reset(); Thread.Sleep(400);
        }
        AppDomain.CurrentDomain.UnhandledException += delegate { Native.RestoreAll(); };
        if (args.Length == 0) CrowApp.Moved(); Application.Run(new CrowApp(quit)); GC.KeepAlive(quit);
        return 0;
    }
}

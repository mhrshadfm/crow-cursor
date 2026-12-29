// Checks for the crow. The groups listed in README.md use simulated mouse input and simulated time; of those, "signs" and "menu" also change the real pointers for a moment.
// The others ("live", "applive", "zoomlive", "drag", "see", "hang", "crash" ...) work with the real pointer and are meant to be watched.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class CrowTest
{
    static int bad; static Sprites art;
    static void Check(bool ok, string what) { if (!ok) bad++; Console.WriteLine((ok ? "  ok    " : "  FAIL  ") + what); }
    static int BeakX(Look l) { Sprite s = art[l.Sprite]; return l.X + (l.Right ? -s.BX : s.BX); }
    static int BeakY(Look l) { return l.Y + art[l.Sprite].BY; }
    static bool OnPoint(Look l) { return BeakX(l) == 0 && BeakY(l) == 0; }

    class Sim
    {
        public Crow C; public double X = 500, Y = 500; public bool Down, Visible = true; public Under On = Under.Plain; public bool Text { get { return On == Under.Text; } set { On = value ? Under.Text : Under.Plain; } } public long T = 1000; bool press;
        public Action<Sim, Look> Seen; public Look L;
        public Sim(int seed) { C = new Crow(art, seed); for (int i = 0; i < C.May.Length; i++) C.May[i] = true; }
        public void Press() { Down = true; press = true; }
        public void Step(double dx, double dy) { X += dx; Y += dy; T += 15; L = C.Update((int)Math.Round(X), (int)Math.Round(Y), Down, press, On, Visible, T); press = false; if (Seen != null) Seen(this, L); }
        public void Run(int ms, double dx, double dy) { for (long e = T + ms; T < e; ) Step(dx, dy); }
    }

    static void Turning()
    {
        double worst = 0; int off = 0, frames = 0; bool allFly = true;
        for (int a = 0; a < 360; a += 5)
        {
            Sim s = new Sim(a); double r = a * Math.PI / 180; s.Run(300, 0, 0);
            s.Seen = delegate(Sim q, Look l) { frames++; if (l.Sprite.StartsWith("fly") && !OnPoint(l)) off++; };
            s.Run(400, 9 * Math.Cos(r), -9 * Math.Sin(r));
            if (!s.L.Sprite.StartsWith("fly")) { allFly = false; continue; }
            double climb = int.Parse(s.L.Sprite.Substring(3).Split('_')[0]) * 15 - 90, shown = s.L.Right ? climb : 180 - climb, d = shown - a; d -= 360 * Math.Round(d / 360);
            worst = Math.Max(worst, Math.Abs(d));
        }
        Check(allFly, "flies in all 72 directions"); Check(worst <= 14, "beak points where it is going, worst error " + worst.ToString("0") + " degrees");
        Check(off == 0, "beak stays on the click point in all " + frames + " flying frames");
        Sim u = new Sim(1); u.Run(300, 0, 0); u.Run(400, -9, 0); bool wasLeft = !u.L.Right; long t = u.T; while (!u.L.Right && u.T - t < 2000) u.Step(9, 0);
        Check(wasLeft && u.L.Right, "turns round from left to right in " + (u.T - t) + " ms");
        u.Run(1500, 0, 0); Check(u.L.Sprite == "sit" && u.L.Right && OnPoint(u.L), "lands facing the way it flew, beak on the point"); 
        u.Run(200, 0, 0); u.Step(1, 0); u.Step(1, 0); u.Run(300, 0, 0); Check(u.L.Sprite == "sit", "a 2 px nudge leaves him sitting");
        Sim c = new Sim(2); c.Run(300, 0, 0); int flips = 0; bool side = false, first = true;
        c.Seen = delegate(Sim q, Look l) { if (!l.Sprite.StartsWith("fly")) return; if (!first && l.Right != side) flips++; first = false; side = l.Right; };
        for (int i = 0; i < 80; i++) c.Step(i % 2 == 0 ? .8 : -.8, -9);
        Check(flips <= 1, "flying straight up does not flicker between left and right, flips: " + flips);
    }
    static bool Air(string n) { return n.StartsWith("fly") || n.StartsWith("hit") || n.StartsWith("jab") || n.StartsWith("coil") || n.StartsWith("carry") || n.StartsWith("open") || n.StartsWith("hoist"); }
    static string Kinds(HashSet<string> h) { List<string> v = new List<string>(h); v.Sort(); h.Clear(); return string.Join(" ", v.ToArray()); }
    static void Walking()
    {
        int wrong = 0, off = 0, frames = 0; string odd = "";
        foreach (double pace in new double[] { 40, 80, 120, 200 }) for (int a = 0; a < 360; a += 15)
        {
            Sim s = new Sim(a); s.Run(400, 0, 0); double r = a * Math.PI / 180, d = pace * .015; bool gone = false;
            s.Seen = delegate(Sim q, Look l) { frames++; gone |= l.Sprite.StartsWith("walk"); if (gone && !l.Sprite.StartsWith("walk")) { wrong++; odd = l + " at " + pace; } if (!OnPoint(l)) off++; };
            s.Run(2500, d * Math.Cos(r), -d * Math.Sin(r)); if (!gone) { wrong++; odd = "never walked at " + pace + " px/s, " + a + " degrees"; }
            if (Math.Abs(Math.Cos(r)) > .3 && s.L.Right != Math.Cos(r) > 0) { wrong++; odd = "faces the wrong way"; }
        }
        Check(wrong == 0, "slow movement, 40 to 200 px a second, 24 directions: walks all the way, facing where he goes " + odd); Check(off == 0, "beak on the click point in all " + frames + " frames");
        Sim n = new Sim(1); n.Run(400, 0, 0); n.Run(1000, 1.5, 0); n.Run(200, 0, 0); Check(n.L.Sprite == "sit" && n.L.Right, "stops walking and sits when you stop");
        Sim f = new Sim(2); f.Run(400, 0, 0); f.Run(600, 1.5, 0); bool walk = f.L.Sprite.StartsWith("walk"); long t = f.T; while (!Air(f.L.Sprite) && f.T - t < 1000) f.Step(10, 0); Check(walk && f.T - t < 100, "speeding up from a walk: takes off after " + (f.T - t) + " ms");
        t = f.T; f.Run(300, 10, 0); t = f.T; while (!f.L.Sprite.StartsWith("walk") && f.T - t < 5000) f.Step(1.5, 0); Check(f.L.Sprite.StartsWith("walk"), "slowing right down in flight: lands and walks on after " + (f.T - t) + " ms");
        Sim k = new Sim(3); k.Run(400, 0, 0); int first = 0; bool flew = false; k.Seen = delegate(Sim q, Look l) { if (Air(l.Sprite)) flew = true; else if (!flew) first++; }; for (int i = 0; i < 12; i++) k.Step(Math.Min(9, i * 1.5), 0); Check(flew && first <= 6, "a normal movement from rest is in the air after " + first * 15 + " ms");
        Sprites small = art; string got = ""; bool good = true;
        foreach (int size in new int[] { 32, 64, 128 })
        {
            art = new Sprites(size);                                     // hand-like movements: slow start, fast middle, slow end
            foreach (int[] m in new int[][] { new int[] { 120, 400, 1 }, new int[] { 200, 600, 1 }, new int[] { 500, 700, 1 }, new int[] { 1200, 800, 1 }, new int[] { 60, 700, 0 }, new int[] { 150, 1500, 0 } })
            {
                Sim h = new Sim(6); h.Run(400, 0, 0); int air = 0, all = 0; h.Seen = delegate(Sim q, Look l) { all++; if (Air(l.Sprite)) air++; };
                double x0 = h.X; int k2 = m[1] / 15; for (int i = 1; i <= k2; i++) { double e = i / (double)k2; e = e * e * (3 - 2 * e); h.Step(x0 + m[0] * e - h.X, 0); }
                double share = 100.0 * air / all; if (size == 32) got += m[0] + " px in " + m[1] + " ms: " + share.ToString("0") + "% flying; "; good &= m[2] == 1 ? share >= 60 : share == 0;
            }
        }
        art = small; Check(good, "hand-like movements at pointer sizes 32, 64 and 128. " + got);
    }
    static void Wings()
    {
        Sim s = new Sim(4); s.Run(400, 0, 0); s.Run(300, 9, 0); s.Run(1200, 9, 0); int beats = 0, prev = -1; HashSet<int> used = new HashSet<int>(); double back = 0;
        s.Seen = delegate(Sim q, Look l) { int f = int.Parse(l.Sprite.Split('_')[1]); used.Add(f); if (f < prev) { beats++; if (prev - f < 6) back++; } prev = f; };
        s.Run(20000, 9, 0); Check(Math.Abs(beats / 20.0 - 3.9) < .1, "steady flight: " + (beats / 20.0).ToString("0.00") + " wingbeats a second (crows: about 3.9)"); Check(used.Count == 12 && back == 0, "every wing position is shown, in order");
        Sim u = new Sim(5); u.Run(400, 0, 0); while (!Air(u.L.Sprite)) u.Step(9, 0); beats = 0; prev = -1; long t = u.T, end = 0; u.Seen = delegate(Sim q, Look l) { int f = int.Parse(l.Sprite.Split('_')[1]); if (f < prev && ++beats == 3) end = q.T; prev = f; }; u.Run(1500, 9, 0);
        double rate = 3000.0 / (end - t); Check(rate > 4.1 && rate < 5.1, "first beats after take-off are quicker: " + rate.ToString("0.0") + " a second");
    }
    static void Clicking()
    {
        foreach (string when in new string[] { "while still moving", "just after stopping", "after 0.8 s of hovering on a button", "after 2 s of hovering on a link", "after a slow final approach" })
        {
            Sim s = new Sim(3); s.Run(400, 0, 0); s.Run(400, 9, 3); double mx = 0;
            if (when.Contains("moving")) mx = 8; if (when.Contains("stopping")) s.Run(120, 0, 0); if (when.Contains("0.8")) s.Run(800, 0, 0); if (when.Contains("2 s")) { s.On = Under.Link; s.Run(2000, 0, 0); } if (when.Contains("approach")) { s.Run(400, 1.2, 0); s.Run(300, 0, 0); }
            long t = s.T, strike = -1; int ground = 0, off = 0; HashSet<string> wings = new HashSet<string>(); bool coil = false; long until = 0;
            s.Seen = delegate(Sim q, Look l) { if (l.Sprite.StartsWith("hit") && strike < 0) strike = q.T - t; if (q.T - t < 700 && !Air(l.Sprite)) ground++; if ((q.Down || l.Sprite.StartsWith("hit")) && !OnPoint(l)) off++; if (l.Sprite.StartsWith("coil")) coil = true; if (Air(l.Sprite)) wings.Add(l.Sprite.Split('_')[1]); };
            s.Press(); s.Run(90, mx, 0); s.Down = false; s.Run(610, mx, 0); until = s.T;
            Check(strike >= 0 && strike <= 30 && ground == 0 && off == 0 && coil && wings.Count >= 6, "click " + when + ": pecks in the air after " + strike + " ms, never lands, wings keep beating");
        }
        Sim q1 = new Sim(4); q1.Run(400, 0, 0); q1.Run(400, 9, 0); int taps = 0; string prev = ""; q1.Seen = delegate(Sim q, Look l) { string k = l.Sprite.Split('_')[0]; if (k.StartsWith("hit") && !prev.StartsWith("hit")) taps++; prev = k; };
        q1.Press(); q1.Step(0, 0); q1.Down = false; q1.Run(400, 0, 0); Check(taps == 2, "a very quick click still shows a full double tap, taps: " + taps);
        Sim d = new Sim(5); d.Run(400, 0, 0); d.Run(400, 9, 0); d.Press(); d.Step(0, 0); int bad1 = 0; d.Seen = delegate(Sim q, Look l) { if (!OnPoint(l) || !Air(l.Sprite)) bad1++; }; d.Run(1500, 4, 2); Check(bad1 == 0, "dragging: flies along holding on, beak on the point");
        foreach (string from in new string[] { "sitting", "walking", "worm hunting" })
        {
            Sim s = new Sim(3); s.Run(400, 0, 0); double mx = 0; if (from == "walking") { mx = 1.5; s.Run(600, mx, 0); } if (from == "worm hunting") for (int i = 0; i < 40000 && !s.L.Sprite.StartsWith("pull"); i++) s.Step(0, 0);
            int wrong = 0; long t = s.T, strike = -1; s.Seen = delegate(Sim q, Look l) { if (l.Sprite == "strike" && strike < 0) strike = q.T - t; if (q.Down && !OnPoint(l)) wrong++; };
            s.Press(); s.Run(90, mx, 0); s.Down = false; s.Run(300, mx, 0); s.Run(400, mx, 0);
            Check(strike >= 0 && strike <= 50 && wrong == 0 && s.L.Sprite.StartsWith(from == "walking" ? "walk" : "sit"), "click while " + from + ": bows and pecks after " + strike + " ms, then " + s.L.Sprite);
        }
    }
    static string Kind(Look l) { string k = ""; foreach (char c in l.Sprite) if (char.IsLetter(c)) k += c; else break; return k; }
    static void Carrying()
    {
        foreach (bool beak in new bool[] { false, true }) foreach (string from in new string[] { "flying", "sitting" })
        {
            string who = (beak ? "beak" : "feet") + ", grabbing while " + from + ": "; Sim s = new Sim(5); s.C.Beak = beak; s.Run(400, 0, 0); if (from == "flying") s.Run(400, 9, 0);
            int off = 0; HashSet<string> kinds = new HashSet<string>(); s.Seen = delegate(Sim q, Look l) { kinds.Add(Kind(l)); if (!OnPoint(l)) off++; };
            s.Press(); s.Run(120, 0, 0); long t = s.T; while (!s.C.Carrying && s.T - t < 500) s.Step(3, 0); long grabbed = s.T - t; kinds.Clear(); s.Run(200, 3, 0); kinds.Clear(); s.Run(1500, 14, -4);
            bool fast = string.Join(",", new List<string>(kinds).ToArray()) == (beak ? "jab" : "carry"), right = s.L.Right; kinds.Clear(); s.Run(300, -14, 0); kinds.Clear(); s.Run(800, -14, 0); fast &= kinds.Count == 1 && !s.L.Right && right;
            Check(grabbed <= 60 && fast && off == 0, who + "has it after " + grabbed + " ms, flies with it both ways, grip exactly on the point");
            s.Run(1000, -1.4, 0); kinds.Clear(); s.Run(600, -1.4, 0); bool slowOk = kinds.Count == 1 && kinds.Contains(beak ? "tug" : "carry") && s.L.Right == beak; Check(slowOk && off == 0, beak ? "  slowly: tugs it along walking backwards" : "  slowly: carries it at a flutter");
            s.Run(5000, 0, 0); Check(s.C.Carrying && off == 0, "  holding still for 5 s: does not let go"); kinds.Clear(); s.Down = false; s.Run(1700, 0, 0); Check(s.L.Sprite == "sit" && !s.C.Carrying && (beak || kinds.Contains("open")), "  letting go: " + (beak ? "" : "opens his claws, ") + "then settles, " + string.Join(" ", new List<string>(kinds).ToArray()));
        }
        Sim p = new Sim(6); p.Run(400, 0, 0); p.Press(); p.Run(150, 0, 0); HashSet<string> sw = new HashSet<string>(); for (int i = 0; i < 100; i++) p.Step(18, 0); string cruise = p.L.Sprite; p.Seen = delegate(Sim q, Look l) { if (l.Sprite.StartsWith("carry")) sw.Add(l.Sprite.Substring(6, 1)); }; p.Run(900, 0, 0); p.Seen = null; p.Run(3000, 0, 0);
        Check(cruise[6] == '4' && sw.Contains("1") && p.L.Sprite[6] == '2', "the load trails behind at speed, swings past when he stops, then hangs straight: 4 -> " + string.Join(",", new List<string>(sw).ToArray()) + " -> " + p.L.Sprite[6]);
        Sim c = new Sim(7); c.Run(400, 0, 0); c.Run(400, 9, 0); bool carried = false; c.Seen = delegate(Sim q, Look l) { carried |= q.C.Carrying; }; c.Press(); c.Run(90, .4, 0); c.Down = false; c.Run(400, 0, 0); Check(!carried, "a click with a slightly shaky hand is still a peck, not a grab");
        foreach (Under u in new Under[] { Under.Text, Under.Other, Under.Hidden }) { Sim n = new Sim(8); n.Run(400, 0, 0); n.On = u; carried = false; n.Seen = delegate(Sim q, Look l) { carried |= q.C.Carrying; }; n.Press(); n.Run(1500, 8, 2); Check(!carried, u == Under.Text ? "selecting text is not a grab" : u == Under.Other ? "an app's own tool (a paint brush) is left alone" : "a pointer hidden by an app is left alone"); }
        Sim z = new Sim(9); z.Run(400, 0, 0); z.On = Under.Size; z.Press(); z.Run(300, 5, 0); Check(z.C.Carrying, "dragging a window edge is a grab"); z.On = Under.Other; z.Run(300, 5, 0); Check(z.C.Carrying, "keeps carrying when Windows switches to a drag sign");
        Sim e = new Sim(11); e.Run(400, 0, 0); e.On = Under.Text; e.Press(); e.Run(200, 5, 0); bool early = e.C.Carrying; e.On = Under.Other; e.Run(60, 5, 0); Check(!early && e.C.Carrying, "dragging a piece of selected text: grabs it as soon as Windows shows a drag sign");
        Sim k = new Sim(12); k.Run(400, 0, 0); k.Run(400, 9, 0); k.Press(); k.Step(9, 0); k.On = Under.Other; k.Step(9, 0); Check(k.C.Carrying, "a very fast file drag: grabs at once when the drag sign shows");
        Sim m = new Sim(10); m.C.GrabButton = false; m.Run(400, 0, 0); m.Press(); m.Run(300, 5, 0); Check(!m.C.Carrying, "the scroll-wheel button is not a grab");
    }
    static Sim Hold(int seed, bool beak, bool flying)                    // a crow who has just picked something up
    {
        Sim s = new Sim(seed); s.C.Beak = beak; s.Run(400, 0, 0); if (flying) s.Run(400, 9, 0); s.Press(); s.Run(150, 0, 0); s.Run(200, 4, 0); if (flying) s.Run(300, 9, 0); return s;
    }
    static int Beats(Sim s, int ms, double dx) { int n = 0, was = -1; Action<Sim, Look> old = s.Seen; s.Seen = delegate(Sim q, Look l) { if (old != null) old(q, l); int f = int.Parse(l.Sprite.Split('_')[1]); if (was >= 0 && f < was) n++; was = f; }; for (int t = 0; t < ms; t += 600) { s.Run(300, dx, 0); s.Run(300, -dx, 0); } s.Seen = old; return n; }
    static void Ideas()
    {
        foreach (bool beak in new bool[] { true, false }) foreach (bool on in new bool[] { true, false })
        {
            string who = (beak ? "beak" : "feet") + (on ? "" : ", switched off") + ": "; int off = 0; Dictionary<string, int> k = new Dictionary<string, int>(); string signs = ""; int sweat = 0;
            Action<Sim, Look> see = delegate(Sim q, Look l) { string n = Kind(l); int v; k.TryGetValue(n, out v); k[n] = v + 1; if (!OnPoint(l)) off++; if (l.Tool != null && !signs.Contains(l.Tool)) signs += l.Tool + " "; if (l.Drop != null) sweat++; };
            // 1. what a drop would do
            Sim s = Hold(11, beak, true); s.C.Signs = on; s.C.Sign = Sign.No; s.Seen = see; s.Run(600, 14, 0); bool flew = signs == ""; s.Run(120, 0, 0); s.Run(150, 0, 0); signs = ""; string wave = ""; int loose = 0;
            s.Seen = delegate(Sim q, Look l) { see(q, l); if (l.Tool == null) return; if (l.Tool.StartsWith("signno")) { char c = l.Tool[6]; if (wave.Length == 0 || wave[wave.Length - 1] != c) wave += c; } Sprite z = art[l.Sprite]; if (l.SX != l.X + (l.Right ? -z.HX : z.HX) || l.SY != l.Y + z.HY) loose++; };
            s.Run(1500, 0, 0); string place = beak ? "_6" : "_beak", red = signs; s.C.Sign = Sign.Move; s.Step(0, 0); bool back = s.L.Tool == null;
            Check(on ? flew && wave.Contains("0121012") && (red.Contains("signno1" + place) || beak && red.Contains("signno1_7")) && !red.Contains("plus") && back && off == 0 && loose == 0 : red == "", who + (on ? "\"no\": flies on while moving fast, waves the red sign when he slows down (" + wave + "), puts it away at once where it is allowed" : "never holds up a red sign"));
            signs = ""; s.C.Sign = Sign.Copy; s.Run(500, 5, 0); s.Run(300, 0, 0); string got = signs; bool slowly = true; if (beak) { signs = ""; s.Run(1500, 1.2, 0); s.Run(300, 1.2, 0); slowly = !on || signs.Contains("signplus0_back"); } signs = ""; s.C.Sign = Sign.Move; s.Run(200, 5, 0);
            Check(on ? got.Contains("signplus0" + place) && !got.Contains("no") && slowly && signs == "" && loose == 0 : got == "", who + (on ? "green + sign only while it would copy, " + (beak ? "in his foot in the air, under his wing on the ground" : "in his beak") : "no green sign"));
            // 2. happy landing
            foreach (Sign end in new Sign[] { Sign.Move, Sign.Copy, Sign.No, Sign.None })
            {
                s = Hold(12, beak, true); s.C.Happy = on; s.C.Sign = end; s.Run(300, 5, 0); s.Run(200, 0, 0); k.Clear(); double top = 0; s.Seen = delegate(Sim q, Look l) { see(q, l); if (l.Sprite == "hop") top = Math.Max(top, -l.Y - art["sit"].BY); }; s.Down = false; long t = s.T; s.Run(120, 0, 0); s.C.Sign = Sign.None; s.Run(2300, 0, 0);
                bool joy = k.ContainsKey("hop") && k.ContainsKey("puff"), want = on && (end == Sign.Move || end == Sign.Copy); Check(joy == want && s.L.Sprite == "sit" && OnPoint(s.L) && (!joy || top >= 5), who + "dropped on " + end + ": " + (joy ? "two hops and a shake, then sits on the point" : "just settles"));
            }
            // 4. tired
            s = Hold(13, beak, true); s.C.Tires = on; off = sweat = 0; k.Clear(); s.Seen = see; int fresh = Beats(s, 3000, 7), early = sweat; Beats(s, 6000, 7); k.Clear(); int late = Beats(s, 3000, 7); bool low = beak ? sweat > 0 : k.ContainsKey("weary");
            Check(on ? early == 0 && late >= fresh * 1.3 && low && off == 0 : sweat == 0 && Math.Abs(late - fresh) <= 1 && !k.ContainsKey("weary"), who + "wingbeats in 3 s at first " + fresh + ", after 9 s " + late + (on ? ", sweating, hangs low, grip exactly on the point" : ", never tires"));
            // 5. feather
            s = Hold(14, beak, true); s.C.Feathers = on; for (int i = 0; i < 40; i++) s.Step(6, 2); s.Run(500, -5, 0); s.Run(500, 5, 0); s.Run(500, -5, 0); int calm = s.C.Shed; for (int j = 0; j < 8; j++) for (int i = 0; i < 6; i++) s.Step(j % 2 == 0 ? 11 : -11, 0); int shed = s.C.Shed;
            Check(calm == 0 && (on ? shed >= 1 && shed <= 4 : shed == 0), who + "carrying about: " + calm + " feathers, one good shake: " + shed); s.Down = false; s.Run(300, 0, 0); shed = s.C.Shed; for (int j = 0; j < 8; j++) for (int i = 0; i < 6; i++) s.Step(j % 2 == 0 ? 11 : -11, 0); Check(s.C.Shed == shed, "  shaking with nothing in his grip: none");
        }
        // interruptions of the happy landing
        Sim h = Hold(15, true, true); h.C.Happy = true; h.C.Sign = Sign.Move; h.Run(200, 3, 0); h.Down = false; h.Run(400, 0, 0); h.Step(3, 1); h.Step(2, 1); bool stays = Kind(h.L) == "hop" || Kind(h.L) == "crouch"; long t1 = h.T; while (Kind(h.L) != "fly" && h.T - t1 < 500) h.Step(9, 0); Check(stays && h.T - t1 <= 120, "happy: a small nudge does not disturb him, moving off does (flying after " + (h.T - t1) + " ms)");
        h = Hold(15, true, true); h.C.Happy = true; h.C.Sign = Sign.Move; h.Run(200, 3, 0); h.Down = false; h.Run(400, 0, 0); h.Press(); t1 = h.T; int wrong = 0; while (h.L.Sprite != "strike" && h.T - t1 < 500) { h.Step(0, 0); if (!OnPoint(h.L)) wrong++; } Check(h.T - t1 <= 60 && wrong == 0, "happy: a click is pecked at once, beak on the point (" + (h.T - t1) + " ms)");
        h = Hold(15, true, true); h.C.Happy = true; h.C.Sign = Sign.Copy; h.Run(200, 3, 0); h.On = Under.Text; h.Down = false; HashSet<string> seen = new HashSet<string>(); h.Seen = delegate(Sim q, Look l) { seen.Add(Kind(l)); }; h.Run(2000, 0, 0); Check(!seen.Contains("hop") && h.L.Sprite == "sit", "happy: dropped into text he just sits, ready for typing");
        // 3. window edges
        foreach (bool beak in new bool[] { true, false }) foreach (string way in new string[] { "right", "left", "up", "down", "top up", "top down", "top still" })
        {
            Sim s = new Sim(16); s.C.Beak = beak; s.C.Stretch = true; s.Run(400, 0, 0); s.Run(300, 9, 0); s.Run(100, 0, 0); s.On = Under.Size; bool top = way.StartsWith("top"); s.C.UpDown = top || way == "up" || way == "down"; s.C.Top = top; int off = 0; HashSet<string> k = new HashSet<string>(); s.Seen = delegate(Sim q, Look l) { k.Add(Kind(l)); if (!OnPoint(l)) off++; };
            s.Press(); s.Step(0, 0); bool first = s.C.Carrying; double dx = way == "right" ? 4 : way == "left" ? -4 : 0, dy = way.EndsWith("down") ? 4 : way.EndsWith("up") ? -4 : 0; if (top) k.Clear(); s.Run(300, dx, dy); k.Clear(); HashSet<string> full = new HashSet<string>(); Action<Sim, Look> old = s.Seen; s.Seen = delegate(Sim q, Look l) { old(q, l); full.Add(l.Sprite); }; s.Run(900, dx, dy); if (top) { int fs = 0; foreach (string n in full) if (n.StartsWith(way == "top up" ? "hoist1" : way == "top down" ? "hoist2" : "hoist0")) fs++; if (fs != 8 || full.Count > (way == "top still" ? 8 : 9)) off += 1000; } s.Run(1500, 0, 0); string want = top ? "hoist" : way == "up" ? "lift" : way == "down" ? "jab" : "heave"; bool only = k.Count == 1 && k.Contains(want), side = dx == 0 || s.L.Right == (dx < 0); k.Clear(); s.Down = false; s.On = Under.Plain; s.Run(top ? 1800 : 600, 0, 0); if (top && !k.Contains("open")) only = false;
            Check(first && only && side && off == 0 && s.L.Sprite == "sit", "window edge " + way + (beak ? "" : " (feet setting)") + ": has it at once (" + want + "), " + (top ? "claws on the edge, flaps, lets go" : "pulls backwards, beak on the edge") + ", then sits");
        }
        Sim w = new Sim(17); w.C.Beak = true; w.Run(400, 0, 0); w.On = Under.Size; w.Press(); w.Run(500, 5, 0); Check(Kind(w.L) == "jab" || Kind(w.L) == "tug", "window edges switched off: carries as before");
        // every extra at once, random hand: nothing may throw, and the grip never leaves the point while the button is down
        Random r = new Random(5); int slips = 0; long steps = 0; for (int run = 0; run < 60; run++)
        {
            Sim s = new Sim(run); s.C.Beak = run % 2 == 0; s.C.Signs = s.C.Happy = s.C.Stretch = s.C.Tires = s.C.Feathers = true; double vx = 0, vy = 0; s.Seen = delegate(Sim q, Look l) { steps++; if (q.C.Carrying && !OnPoint(l)) slips++; foreach (string n in new string[] { l.Sprite, l.Tool, l.Drop }) if (n != null) { Sprite z = art[n]; } };
            for (int i = 0; i < 400; i++) { if (r.Next(20) == 0) { vx = r.Next(-20, 21); vy = r.Next(-20, 21); } if (r.Next(12) == 0) vx = vy = 0; if (r.Next(25) == 0) { if (s.Down) s.Down = false; else s.Press(); } if (r.Next(15) == 0) { s.On = (Under)r.Next(Enum.GetValues(typeof(Under)).Length); s.C.Way = s.On == Under.Size ? new string[] { "we", "ns", "nwse", "nesw" }[r.Next(4)] : s.On == Under.Pan ? new string[] { "n", "ne", "e", "se", "s", "sw", "w", "nw", "move", "we", "ns" }[r.Next(11)] : ""; s.C.Glass = s.On == Under.Zoom ? (Glass)r.Next(1, 4) : Glass.None; s.C.Top = r.Next(2) == 0; } if (r.Next(15) == 0) s.C.Sign = (Sign)r.Next(4); s.C.UpDown = r.Next(2) == 0; s.Step(vx, vy); }
        }
        Check(slips == 0, "all extras at once with a wild hand: " + steps + " frames, grip never off the point");
    }
    static void Plus()                                                  // reading the little icon in Windows' label, at several sizes and in the dark style
    {
        foreach (int n in new int[] { 17, 21, 26, 34 }) foreach (bool dark in new bool[] { false, true }) foreach (string what in new string[] { "plus", "move", "link", "no", "busy", "empty" })
        {
            using (Bitmap b = new Bitmap(n, n)) using (Graphics g = Graphics.FromImage(b)) using (Pen p = new Pen(dark ? Color.White : Color.FromArgb(40, 40, 40), n / 15f))
            {
                g.Clear(dark ? Color.FromArgb(44, 44, 44) : Color.FromArgb(249, 249, 249)); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; float a = n * .18f, z = n * .78f, m = n * .48f;
                if (what == "plus") { g.DrawLine(p, a, m, z, m); g.DrawLine(p, m, a, m, z); } if (what == "move") { g.DrawLine(p, a * .6f, m, z, m); g.DrawLine(p, m * 1.1f, a, z, m); g.DrawLine(p, m * 1.1f, z, z, m); }
                if (what == "link") { g.DrawLine(p, a, z, z, a); g.DrawLine(p, a * 1.5f, a, z, a); g.DrawLine(p, z, a, z, m * 1.3f); } if (what == "no") { g.DrawEllipse(p, a, a, z - a, z - a); g.DrawLine(p, a * 1.6f, a * 1.6f, z * .9f, z * .9f); } if (what == "busy") { Random r = new Random(n); for (int i = 0; i < n * n / 2; i++) b.SetPixel(r.Next(n), r.Next(n), Color.FromArgb(r.Next(256), r.Next(256), r.Next(256))); }
                bool got = Mouse.IsPlus(b); if (got != (what == "plus")) Check(false, what + " at " + n + (dark ? " dark" : "") + " read as " + (got ? "plus" : "not plus"));
            }
        }
        Check(bad == 0, "tells the + from the arrows, the forbidden sign and a busy background, 4 sizes, light and dark");
    }
    static void Text()
    {
        Sim s = new Sim(7); s.Run(400, 0, 0); s.Run(400, 9, 1); s.Text = true; long t = s.T; while (s.L.Sprite != "sit" && s.T - t < 3000) s.Step(0, 0); Check(s.T - t <= 300, "flying onto text: down and sitting " + (s.T - t) + " ms after you stop");
        HashSet<string> seen = new HashSet<string>(); s.Seen = delegate(Sim q, Look l) { seen.Add(l.ToString()); }; s.Run(10 * 60 * 1000, 0, 0);
        Check(seen.Count == 1 && s.L.Sprite == "sit" && OnPoint(s.L), "over text for 10 minutes: one single still pose");
        seen.Clear(); s.Press(); s.Run(90, 0, 0); s.Down = false; s.Run(600, 0, 0); string all = string.Join(" ", new List<string>(seen).ToArray()); Check(all.Contains("strike") && !all.Contains("hit") && !all.Contains("fly"), "clicking in text: pecks the ground");
        seen.Clear(); s.Run(60000, 0, 0); Check(seen.Count == 1 && s.L.Sprite == "sit", "then sits perfectly still while you type");
        Sim f = new Sim(8); f.Run(400, 0, 0); f.Run(400, 9, 0); f.Text = true; bool strike = false; int air = 0; f.Seen = delegate(Sim q, Look l) { strike |= l.Sprite == "strike"; if (Air(l.Sprite)) air++; }; f.Press(); f.Run(90, 0, 0); f.Down = false; f.Run(1500, 0, 0); Check(strike && air == 0 && f.L.Sprite == "sit", "clicking text before he has landed: comes down, pecks the ground, sits");
        Sim d = new Sim(9); d.Run(400, 0, 0); d.Text = true; d.Press(); d.Step(0, 0); int bad1 = 0; d.Seen = delegate(Sim q, Look l) { if (!OnPoint(l) || Air(l.Sprite)) bad1++; }; d.Run(1500, 7, 1); Check(bad1 == 0, "selecting text, even fast: beak stays down on the point");
        s.Text = false; int acts = 0; s.Seen = delegate(Sim q, Look l) { if (q.C.Acting) acts++; }; s.Run(60000, 0, 0); Check(acts > 0, "off the text he starts wandering again");
        for (int i = 0; i < 40000 && !s.C.Acting; i++) s.Step(0, 0); s.Text = true; s.Step(0, 0); Check(s.L.Sprite == "sit" && OnPoint(s.L), "text appearing under him mid-walk: back to sitting at once");
        s.Text = false; s.Visible = false; acts = 0; s.Run(60000, 0, 0); Check(acts == 0, "no antics while the pointer is hidden or busy");
    }
    static void Idle()
    {
        int minX = 0, maxX = 0, badRest = 0, returns = 0, longest = 0, len = 0, repeats = 0; long first = -1; bool was = false; int[] times = new int[Act.All.Length]; string order = ""; int walks = 0, doings = 0, inRow = 0; long restFrom = 0, walking = 0, alone = 0; List<double> waits = new List<double>(); HashSet<int> spots = new HashSet<int>();
        for (int seed = 0; seed < 6; seed++)
        {
            Sim s = new Sim(seed); was = false; int last = -1; bool lastDid = false; restFrom = 0; HashSet<int> round = new HashSet<int>();
            s.Seen = delegate(Sim q, Look l)
            {
                if (q.C.Acting && first < 0) first = q.T - 1000; int d = q.C.Doing; alone += 15; if (l.Sprite.StartsWith("walk")) { walking += 15; spots.Add(l.X); }
                if (q.C.Acting && !was) { if (restFrom > 0) waits.Add((q.T - restFrom) / 1000.0); if (d >= 0) { doings++; if (lastDid) inRow++; } else walks++; lastDid = d >= 0; if (seed == 0 && q.T < 260000) order += (restFrom > 0 ? ((q.T - restFrom) / 1000.0).ToString("0.0") + "s, " : "") + (d >= 0 ? Act.All[d].Key : "walk") + ", "; }
                if (was && !q.C.Acting) restFrom = q.T;
                if (q.C.Acting && !was && d >= 0) { times[d]++; if (d == last) repeats++; if (round.Contains(d)) { if (round.Count < 22) repeats++; round.Clear(); } round.Add(d); last = d; }
                minX = Math.Min(minX, l.X); maxX = Math.Max(maxX, l.X); len = q.C.Acting ? len + 15 : 0; longest = Math.Max(longest, len);
                if (was && !q.C.Acting) { returns++; if (!OnPoint(l) || l.Sprite != "sit") badRest++; }
                was = q.C.Acting;
            };
            s.Run(60 * 60 * 1000, 0, 0);
        }
        int least = 999; foreach (int t in times) least = Math.Min(least, t); Console.WriteLine("  first few: " + order); Console.WriteLine("  in 6 hours alone: " + returns + " acts, each of the " + times.Length + " at least " + least + " times, body range " + minX + ".." + maxX + " px, longest with a walk there and back " + longest / 1000.0 + " s");
        Check(times.Length == 23 && least >= 10 && repeats == 0, "23 different things, all of them come up before one comes back"); Check(first < 12100, "starts after " + first + " ms alone");
        waits.Sort(); double all = 0; foreach (double w in waits) all += w; double mean = all / waits.Count, low = waits[waits.Count / 10], mid = waits[waits.Count / 2], high = waits[waits.Count * 9 / 10];
        Console.WriteLine("  pauses: " + waits[0].ToString("0.0") + " to " + waits[waits.Count - 1].ToString("0.0") + " s, average " + mean.ToString("0.0") + ", one in ten under " + low.ToString("0.0") + ", half under " + mid.ToString("0.0") + ", one in ten over " + high.ToString("0.0") + "; walking " + 100 * walking / alone + "% of the time");
        Check(waits[0] >= 1.9 && waits[waits.Count - 1] <= 30.5 && high > 3 * low, "the pauses are really different"); Check(walks > doings * 1.5 && walks < doings * 2.6 && inRow < doings / 4, "walks about " + walks + " times, does something " + doings + " times, two things in a row " + inRow + " times");
        Check(returns > 300 && badRest == 0, "every one of " + returns + " acts ends with the beak back on the point");
        int late = 0, n = 0; for (int act = 0; act < 23; act++) for (int part = 0; part < 6; part++) foreach (int px in new int[] { 1, 6 })
        { Sim s = new Sim(act * 7 + part); for (int i = 0; i < 23; i++) s.C.May[i] = i == act; while (s.C.Doing != act) s.Step(0, 0); s.Run(150 + part * 700, 0, 0); if (!s.C.Acting) continue; n++; s.Step(px, 0); if (!OnPoint(s.L) || s.C.Acting || s.L.Drop != null) late++; }
        Check(late == 0 && n > 200, "touching the mouse in the middle of any act (" + n + " tries) puts the beak on the point in the very next frame, props gone");
        int lost = 0, m = 0; for (int go = 0; go < 200; go++) { Sim s = new Sim(go); while (!s.C.Acting || s.C.Doing >= 0) s.Step(0, 0); s.Run(200 + go * 37, 0, 0); if (!s.C.Acting || s.C.Doing >= 0) continue; m++; s.Step(go % 2 == 0 ? 1 : 6, 0); if (!OnPoint(s.L) || s.C.Acting) lost++; }
        Check(lost == 0 && m > 100, "touching the mouse in the middle of a walk (" + m + " tries) puts the beak on the point in the very next frame");
        Sim none = new Sim(5); for (int i = 0; i < 23; i++) none.C.May[i] = i == 3; HashSet<int> only = new HashSet<int>(); none.Seen = delegate(Sim q, Look l) { if (q.C.Doing >= 0) only.Add(q.C.Doing); }; none.Run(200000, 0, 0); bool one = only.Count == 1 && only.Contains(3); none.C.May[3] = false; none.Run(20000, 0, 0); only.Clear(); none.Run(100000, 0, 0);
        Check(one && only.Count == 0, "only does what is ticked; with nothing ticked he just looks around");
        Sim p = new Sim(6); p.C.May[2] = p.C.May[9] = false; p.Run(1000, 0, 0); p.C.Parade(); string row = ""; int now = -1; p.Seen = delegate(Sim q, Look l) { int d = q.C.Doing; if (d >= 0 && d != now) row += d + " "; now = d; }; long t0 = p.T; p.Run(1000, 0, 0); p.Step(8, 0); while ((p.C.Due > 0 || p.C.Acting) && p.T - t0 < 400000) p.Step(0, 0);
        Check(row == "0 1 3 4 5 6 7 8 10 11 12 13 14 15 16 17 18 19 20 21 22 ", "\"Show me all of these now\": every ticked one in order, " + (p.T - t0) / 1000 + " s, going on after the mouse is moved once: " + row);
        p = new Sim(6); p.Run(1000, 0, 0); p.C.Parade(); while (p.C.Doing != 1) p.Step(0, 0); foreach (int off in new int[] { 2, 4, 5 }) p.C.May[off] = false; row = ""; now = 1; p.Seen = delegate(Sim q, Look l) { int d = q.C.Doing; if (d >= 0 && d != now) row += d + " "; now = d; }; while (now != 7) p.Step(0, 0);
        for (int i = 0; i < 23; i++) p.C.May[i] = false; while (p.C.Acting) p.Step(0, 0); row += "| "; now = -1; p.Run(60000, 0, 0); Check(row == "3 6 7 | " && p.C.Due == 0, "unticking some of them, then all, while he shows them: he leaves those out: " + row);
    }
    static void Store()                                                 // half an hour alone at the biggest pointer: the drawn pointers he keeps stay few
    {
        Sprites small = art; art = new Sprites(128); IntPtr me = Process.GetCurrentProcess().Handle; int gdi = GetGuiResources(me, 0), user = GetGuiResources(me, 1), g = 0, u = 0; long mem = 0; Look had = new Look(); int drawn = 0;
        using (Stage stage = new Stage(art))
        {
            Sim s = new Sim(3); s.Seen = delegate(Sim q, Look l) { if (l.Same(had)) return; had = l; stage.Get(l); if (++drawn % 25 != 0) return; g = Math.Max(g, GetGuiResources(me, 0)); u = Math.Max(u, GetGuiResources(me, 1)); mem = Math.Max(mem, Process.GetCurrentProcess().PrivateMemorySize64); }; s.Run(30 * 60 * 1000, 0, 0);
        }
        art = small; Check(g - gdi < 2500 && u - user < 1000 && GetGuiResources(me, 0) - gdi < 10 && GetGuiResources(me, 1) - user < 10, drawn + " pictures shown at the biggest size: at most " + (g - gdi) + " GDI and " + (u - user) + " USER handles, " + mem / 1048576 + " MB, all given back");
    }
    static void ShowRest(string file, int seed, int seconds)            // what he does by himself: ms|pose right X Y held SX SY extra DX DY
    {
        List<string> o = new List<string>(); string last = ""; Sim s = new Sim(seed); s.Seen = delegate(Sim q, Look l) { string r = Row(q.C.Acting ? q.C.Doing >= 0 ? Act.All[q.C.Doing].Key : "walk" : "sit", q.T - 1000, l), look = r.Substring(r.IndexOf('|', r.IndexOf('|') + 1)); if (look != last) o.Add(r); last = look; }; s.Run(seconds * 1000, 0, 0); o.Add(Row("end", s.T - 1000, s.L)); File.WriteAllLines(file, o.ToArray());
    }
    static void Acts()                                                  // every scene as drawn
    {
        foreach (int size in new int[] { 32, 48, 64, 96, 128, 256 })
        {
            Sprites a = new Sprites(size); int missing = 0, big = 0, frames = 0; string odd = "", widest = "";
            foreach (Act act in Act.All) { double end = 0; int ms = 0; foreach (Act.Frame f in act.Frames) { frames++; ms += f.Ms; Sprite s; if (!a.All.TryGetValue(f.Pose, out s)) { missing++; odd += f.Pose + " "; continue; } int c = new Picture(a, new Look(f.Pose, false, -a["sit"].BX, -a["sit"].BY - (int)(f.Up * .55 * a.Scale))).Size; if (c > big) { big = c; widest = act.Key; } end = f.Along; }
                if (size == 32 && act.Key != "worm") { if (Math.Abs(end) > .01) odd += act.Key + " ends " + end + " away "; if (act.Frames[act.Frames.Length - 1].Pose != "sit") odd += act.Key + " does not end sitting "; if (ms < 1500 || ms > 14000) odd += act.Key + " takes " + ms + " ms "; } }
            Check(missing == 0 && odd == "" && big <= 128 * a.Scale, "pointer size " + size + ": all " + frames + " frames are there, start and end sitting on the spot, biggest canvas " + big + " px (" + widest + ") " + odd);
        }
        string times = ""; foreach (Act act in Act.All) { int ms = 0; foreach (Act.Frame f in act.Frames) ms += f.Ms; times += act.Key + " " + (ms / 1000.0).ToString("0.0") + ", "; Console.Write(""); } Console.WriteLine("  seconds: " + times);
    }
    // ---- the real Windows pointer
    [DllImport("user32.dll")] static extern bool GetIconInfo(IntPtr c, out Native.ICONINFO i);
    [DllImport("user32.dll")] static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int cx, int cy, uint step, IntPtr brush, uint flags);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr p, int which);
    class Patch : Form
    {
        public Patch() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; Size = new Size(36, 36); BackColor = Color.White; Cursor = Cursors.IBeam; }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= 0x08000000; return p; } }
    }
    static int Worst(IntPtr cur, Look l, Color bg)                      // biggest difference between what Windows draws and the artwork
    {
        Native.ICONINFO i; if (!GetIconInfo(cur, out i)) return 999; Bitmap m = Image.FromHbitmap(i.hbmMask); int size = m.Width; m.Dispose(); Native.DeleteObject(i.hbmMask); Native.DeleteObject(i.hbmColor);
        int worst = 0; Sprite s = art[l.Sprite];
        using (Bitmap b = new Bitmap(size, size, PixelFormat.Format24bppRgb))
        {
            using (Graphics g = Graphics.FromImage(b)) g.Clear(bg); IntPtr h = b.GetHbitmap(), dc = CreateCompatibleDC(IntPtr.Zero), old = SelectObject(dc, h);
            DrawIconEx(dc, 0, 0, cur, size, size, 0, IntPtr.Zero, 3); SelectObject(dc, old); DeleteDC(dc);
            using (Bitmap o = Image.FromHbitmap(h)) for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                int sx = x - i.xHotspot - l.X, sy = y - i.yHotspot - l.Y - s.OY; sx = l.Right ? -sx - s.OX : sx - s.OX; int p = sx >= 0 && sy >= 0 && sx < s.W && sy < s.H ? s.Px[sy * s.W + sx] : 0;
                double a = (p >> 24 & 255) / 255.0; Color c = o.GetPixel(x, y);
                worst = Math.Max(worst, (int)Math.Max(Math.Abs(c.R - ((p >> 16 & 255) * a + bg.R * (1 - a))), Math.Max(Math.Abs(c.G - ((p >> 8 & 255) * a + bg.G * (1 - a))), Math.Abs(c.B - ((p & 255) * a + bg.B * (1 - a))))));
            }
            Native.DeleteObject(h);
        }
        return worst;
    }
    static void Live()
    {
        Stage stage = new Stage(art); Console.WriteLine("  pointer size in Windows: " + art.Pointer);
        try
        {
            int worst = 0; string where = "";
            foreach (Look l in new Look[] { new Look("sit", false, -art["sit"].BX, -art["sit"].BY), new Look("sit", true, art["sit"].BX, -art["sit"].BY), new Look("fly9_3", true, art["fly9_3"].BX, -art["fly9_3"].BY), new Look("strike", false, -art["strike"].BX, -art["strike"].BY), new Look("hit4_6", true, art["hit4_6"].BX, -art["hit4_6"].BY), new Look("coil9_2", false, -art["jab9_2"].BX, -art["jab9_2"].BY), new Look("pull2", true, -17, -art["sit"].BY) })
            {
                if (!stage.Show(l, 32512, true)) { Check(false, "set " + l); continue; } for (int k = 0; k < 30; k++) stage.Show(l, 32512, false);
                foreach (int id in Native.Ids) foreach (Color bg in new Color[] { Color.White, Color.FromArgb(40, 44, 52) }) { int d = Worst(Native.LoadCursor(IntPtr.Zero, id), l, bg); if (d > worst) { worst = d; where = l + " as " + id; } }
            }
            Check(worst <= 2, "all " + Native.Ids.Length + " Windows pointers show the smooth crow, worst pixel off by " + worst + " of 255 " + where);
            using (Patch p = new Patch())
            {
                Mouse m = new Mouse(); m.Read(); Point c = Cursor.Position; p.Location = new Point(c.X - 18, c.Y - 18); p.Show(); bool text = false, seen = false; Stopwatch w = Stopwatch.StartNew();
                while (w.ElapsedMilliseconds < 700 && !text) { Application.DoEvents(); Thread.Sleep(15); m.Read(); text |= (m.Over == Under.Text); seen |= m.Visible; }
                p.Cursor = Cursors.Default; bool arrow = false; w.Restart(); while (w.ElapsedMilliseconds < 700 && !arrow) { Application.DoEvents(); Thread.Sleep(15); m.Read(); arrow |= m.Visible && !(m.Over == Under.Text); }
                Check(text, "recognises a real text area under the pointer although it shows the crow"); Check(arrow, "and recognises leaving it"); string wrong = "";
                for (int k = 0; k < Native.Ids.Length; k++) { p.Cursor = new Cursor(Native.LoadCursor(IntPtr.Zero, Native.Ids[k])); bool hit = false; w.Restart(); while (w.ElapsedMilliseconds < 500 && !hit) { Application.DoEvents(); Thread.Sleep(8); m.Read(); hit = m.Id == Native.Ids[k] && m.Over == Native.Says[k] && m.Way == Native.Ways[k] && m.Visible && !m.Own; } if (!hit) wrong += Native.Says[k] + Native.Ways[k] + "=" + m.Over + " "; }
                Check(wrong == "", "tells all 17 real Windows pointers apart while they all show the crow " + wrong);
            }
            IntPtr me = new IntPtr(-1); Sim s = new Sim(9); Look last = new Look(); int shows = 0; long most = 0; Stopwatch t = new Stopwatch(), one = new Stopwatch(); int gdi0 = 0, user0 = 0;
            s.Seen = delegate(Sim q, Look l) { if (l.Same(last)) return; last = l; one.Restart(); t.Start(); stage.Show(l, 32512, true); t.Stop(); most = Math.Max(most, one.ElapsedTicks); shows++; };
            for (int i = 0; i < 60; i++) { double a = i * .7; s.Run(700, 9 * Math.Cos(a), 9 * Math.Sin(a)); s.Press(); s.Run(90, 0, 0); s.Down = false; s.Run(i % 4 == 0 ? 15000 : 500, 0, 0); s.Run(600, 1.5 * Math.Sin(a), 1); if (i == 9) { stage.Dispose(); gdi0 = GetGuiResources(me, 0); user0 = GetGuiResources(me, 1); } }
            Console.WriteLine("  " + shows + " pose changes, average " + (t.Elapsed.TotalMilliseconds / shows).ToString("0.00") + " ms, slowest " + (most * 1000.0 / Stopwatch.Frequency).ToString("0.0") + " ms; GDI " + gdi0 + "->" + GetGuiResources(me, 0) + ", USER " + user0 + "->" + GetGuiResources(me, 1));
            Check(t.Elapsed.TotalMilliseconds / shows < 3, "pose changes are fast"); int g1 = GetGuiResources(me, 0), u1 = GetGuiResources(me, 1); stage.Dispose(); int g2 = GetGuiResources(me, 0), u2 = GetGuiResources(me, 1);
            Console.WriteLine("  handles with the pose store empty: GDI " + gdi0 + " early, " + g2 + " at the end; USER " + user0 + " early, " + u2 + " at the end; fullest GDI " + g1 + ", USER " + u1);
            Check(user0 > 0 && gdi0 > 0 && g2 - gdi0 < 10 && u2 - user0 < 10, "no handle leak"); Check(g1 < 2500 && u1 < 1000, "pose store stays far below Windows' 10000 limit");
        }
        finally { Native.RestoreAll(); stage.Dispose(); }
        foreach (int size in new int[] { 32, 48, 80, 128, 256 })
        { Sprites a = new Sprites(size); Stage st = new Stage(a); Sprite b = a["bow"]; bool ok = st.Get(new Look("bow", false, -b.BX, -b.BY)) != IntPtr.Zero && st.Get(new Look("fly0_0", true, 0, 0)) != IntPtr.Zero; st.Dispose(); Check(ok, "pointer size " + size + " works"); }
    }
    // A real Windows drag inside a small window of our own under the pointer. The mouse is not moved or pressed; the screen is filmed to see the result.
    static Process Film(string dir, Rectangle r)
    {
        foreach (string f in Directory.GetFiles(dir, "cap_*.png")) File.Delete(f);
        Rectangle scr = Screen.FromRectangle(r).Bounds; int idx = Array.FindIndex(Screen.AllScreens, delegate(Screen q) { return q.Bounds == scr; });
        ProcessStartInfo i = new ProcessStartInfo("ffmpeg", "-loglevel error -f lavfi -i ddagrab=output_idx=" + idx + ":framerate=30:offset_x=" + (r.X - scr.X) + ":offset_y=" + (r.Y - scr.Y) + ":video_size=" + r.Width + "x" + r.Height + ",hwdownload,format=bgra -t 3.2 \"" + Path.Combine(dir, "cap_%03d.png") + "\"");
        i.UseShellExecute = false; i.CreateNoWindow = true; Process p = Process.Start(i); Stopwatch w = Stopwatch.StartNew(); while (w.ElapsedMilliseconds < 4000 && !File.Exists(Path.Combine(dir, "cap_002.png"))) { Application.DoEvents(); Thread.Sleep(10); } return p;
    }
    static void Forget(Process film, string dir) { if (film == null) return; if (!film.HasExited) { film.Kill(); film.WaitForExit(); } foreach (string f in Directory.GetFiles(dir, "cap_*.png")) File.Delete(f); }      // the mouse is in use: nothing of the user's screen is kept
    static Patch Under_(out Rectangle r)
    {
        Point c = Cursor.Position; Rectangle s = Screen.FromPoint(c).Bounds; r = new Rectangle(Math.Max(s.X, Math.Min(s.Right - 200, c.X - 100)), Math.Max(s.Y, Math.Min(s.Bottom - 200, c.Y - 100)), 200, 200);
        Patch p = new Patch(); p.Cursor = Cursors.Default; p.AllowDrop = true; p.Bounds = r; p.Show(); Application.DoEvents(); return p;
    }
    static bool Resting(int ms, int wait)                               // wait for a moment when the real mouse is not in use
    {
        Stopwatch w = Stopwatch.StartNew(), still = Stopwatch.StartNew(); Point p = Cursor.Position;
        while (w.ElapsedMilliseconds < wait) { Thread.Sleep(20); if (Cursor.Position != p) { p = Cursor.Position; still.Restart(); } if (still.ElapsedMilliseconds >= ms) return true; } return false;
    }
    static void Drag(string dir, bool beak)
    {
        Stopwatch all = Stopwatch.StartNew();
        for (int go = 1; all.ElapsedMilliseconds < 35000; go++) { if (!Resting(2500, 9000)) continue; if (DragOnce(dir, beak)) return; Console.WriteLine("  the real mouse moved during try " + go + ", again"); }
        Check(false, "no quiet moment for the drag test");
    }
    [StructLayout(LayoutKind.Sequential)] struct GUI { public int cb, flags; public IntPtr active, focus, capture, menu, move, caret; public int l, t, r, b; }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread, ref GUI g);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr w, uint msg, IntPtr a, IntPtr b);
    [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr w, ref Native.POINT p);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    // The drag runs on its own thread, like in another program; the crow ticks here every 15 ms, like in the app.
    static bool DragOnce(string dir, bool beak)
    {
        Rectangle r = new Rectangle(); Director d = new Director(Sprites.WantedPointer(), 1); d.Crow.Beak = beak; d.Crow.Signs = d.Crow.Happy = d.Crow.Stretch = d.Crow.Tires = d.Crow.Feathers = true; Process film = null; bool quiet = true; string plan = "", poses = ""; int after = 0; Point home = Cursor.Position;
        int covers = 0, frames = 0, bare = 0, asks = 0; bool back = false; string signs = "", log = ""; uint thread = 0; Stopwatch w = Stopwatch.StartNew(); long start = long.MaxValue, end = long.MaxValue; bool over = false;
        ManualResetEvent shown = new ManualResetEvent(false), go = new ManualResetEvent(false);
        Thread t = new Thread(delegate()
        {
            Patch p = Under_(out r); thread = GetCurrentThreadId(); shown.Set(); while (!go.WaitOne(3)) Application.DoEvents();
            DragDropEffects allow = DragDropEffects.Move; p.DragEnter += delegate(object o, DragEventArgs e) { e.Effect = allow; }; p.DragOver += delegate(object o, DragEventArgs e) { e.Effect = allow; };
            p.QueryContinueDrag += delegate(object o, QueryContinueDragEventArgs e) { asks++; long q = w.ElapsedMilliseconds; allow = q > end - 500 ? DragDropEffects.Copy : q > end - 1000 ? DragDropEffects.None : DragDropEffects.Move; e.Action = q > end ? DragAction.Cancel : DragAction.Continue; };
            p.DoDragDrop("a file", DragDropEffects.All); over = true; Stopwatch z = Stopwatch.StartNew(); while (z.ElapsedMilliseconds < 1900) { Application.DoEvents(); Thread.Sleep(3); } p.Dispose();
        });
        t.SetApartmentState(ApartmentState.STA); t.IsBackground = true;
        try
        {
            t.Start(); shown.WaitOne(); Thread.Sleep(60); if (!OnTopOf(Process.GetCurrentProcess())) { { System.Text.StringBuilder b = new System.Text.StringBuilder(99); IntPtr on = WindowFromPoint(Cursor.Position); GetClassNameW(on, b, 99); Rectangle q; GetWindowRect(on, out q); Console.WriteLine("  another window (" + b + ") lies over the test window; test window " + r + ", mouse " + Cursor.Position + ", moved " + (Cursor.Position != home)); } quiet = false; go.Set(); end = 0; return false; } film = Film(dir, r); Nudge(); Mouse m = new Mouse(); long t0 = w.ElapsedMilliseconds; start = t0 + 300; end = start + 1500; double a = 0; bool was = false; int n = 0;
            while (w.ElapsedMilliseconds < end + 900 && t.IsAlive)
            {
                long now = w.ElapsedMilliseconds; bool down = now >= start && now < end - 30 && !over; if (now > start + 700 && d.Crow.Shed == 0) d.Crow.Shed = 1; if (now >= start + 90) go.Set(); Application.DoEvents(); if (!m.Read()) continue; if (Math.Abs(Cursor.Position.X - home.X) + Math.Abs(Cursor.Position.Y - home.Y) > 1) { quiet = false; Forget(film, dir); end = 0; break; }
                m.Pressed = down && !was; was = down; m.Down = m.Grab = down; if (now > start + 45 && now < end - 60) a += .4; m.X += (int)(Math.Sin(a / 4) * 40); m.Y += (int)(Math.Cos(a / 4) * 14) - 14;
                Look l = d.Frame(m, now); if (!d.Crow.Carrying && now > end - 30 && m.Over == Under.Other && !d.Covering) after++; if (d.Crow.Carrying && !plan.EndsWith(m.Sign + " ")) plan += m.Sign + " "; string kind = Kind(l) + (l.Tool == null ? "" : l.Tool.StartsWith("signno") ? "-NO" : "-PLUS"); if (!poses.EndsWith(" " + kind)) poses += " " + kind; if (n++ % 10 == 0) log += (now - start) + ":" + m.Over + "/" + d.Crow.State + (d.Covering ? "/covered " : " ");
                if (d.Crow.Carrying) { frames++; if (d.Covering) covers++; else if (m.Over == Under.Other) bare++; if (!signs.Contains(m.Over.ToString())) signs += m.Over + " "; }
                GUI g = new GUI(); g.cb = Marshal.SizeOf(g); if (now >= start + 90 && !over && GetGUIThreadInfo(thread, ref g) && g.capture != IntPtr.Zero) { Native.POINT c0 = new Native.POINT(); c0.X = home.X; c0.Y = home.Y; ScreenToClient(g.capture, ref c0); PostMessage(g.capture, 0x200, new IntPtr(1), new IntPtr((c0.Y << 16) | (c0.X & 0xffff))); }      // keeps the drag loop turning without a real mouse
                Thread.Sleep(12);
            }
            t.Join(2500); m.Read(); back = !m.DragSign;
        }
        finally { d.Dispose(); Native.RestoreAll(); if (film != null && !film.WaitForExit(4000)) film.Kill(); }
        Console.WriteLine("  drag asked " + asks + " times, finished: " + over + "; " + log); if (!quiet) return false;
        if (bare == 0 && (!over || !signs.Contains("Other"))) { Console.WriteLine("  no result: the artificial drag stalled or Windows showed no drag sign"); return false; }
        Console.WriteLine("  he understood: " + plan + "| poses:" + poses + " | feathers still falling " + d.Falling);
        Check(plan.Contains("Move No Copy"), "reads Windows' own move, not-allowed and copy signs"); Check(poses.Contains("-NO") && poses.Contains("-PLUS") && poses.Contains("hop") && poses.Contains("puff"), "red sign, green sign, happy after the drop");
        Console.WriteLine("  while carrying, Windows wanted: " + signs + "; frames " + frames + ", covered " + covers + ", drag sign left visible " + bare); Check(over && frames > 40 && covers > 20 && bare == 0, "covers Windows' drag signs"); Check(!d.Covering && after == 0, "no drag sign flashes after the drop (" + after + "), and he uncovers when it is gone"); Check(back, "no drag sign left over");
        Rectangle r2; Patch q2 = Under_(out r2); Mouse m2 = new Mouse(); Stopwatch z2 = Stopwatch.StartNew(); bool shows = false; while (z2.ElapsedMilliseconds < 600 && !shows) { Application.DoEvents(); Thread.Sleep(15); m2.Read(); shows = m2.Visible; } q2.Dispose();
        Check(shows, "the normal pointer is showing afterwards"); return true;
    }
    /// Every pointer that is not the plain arrow or text: what he shows sitting, walking, flying and clicking, both ways round.
    static void Pointers(bool zoomOnly)
    {
        List<object[]> all = new List<object[]>();                      // pointer, way, glass, what he holds facing left, facing right
        all.Add(new object[] { Under.Zoom, "", Glass.In, "in", "in" }); all.Add(new object[] { Under.Zoom, "", Glass.Out, "out", "out" }); all.Add(new object[] { Under.Zoom, "", Glass.Empty, "none", "none" });
        if (!zoomOnly)
        {
            foreach (string v in new string[] { "we we", "ns ns", "nwse nesw", "nesw nwse" }) all.Add(new object[] { Under.Size, v.Split(' ')[0], Glass.None, v.Split(' ')[0], v.Split(' ')[1] });
            foreach (string v in new string[] { "n n", "ne nw", "e w", "se sw", "s s", "sw se", "w e", "nw ne", "move move", "we we", "ns ns" }) all.Add(new object[] { Under.Pan, v.Split(' ')[0], Glass.None, v.Split(' ')[0], v.Split(' ')[1] });
            foreach (string v in new string[] { "Move move move", "No no no", "Busy sand sand", "Work clock clock", "Help help helpr", "Pin pin pin", "Person person person", "Copy plus plus", "Alias alias aliasr", "Menu menu menu" }) { string[] w = v.Split(' '); all.Add(new object[] { Enum.Parse(typeof(Under), w[0]), "", Glass.None, w[1], w[2] }); }
        }
        foreach (object[] v in all) foreach (int size in new int[] { 32, 64 }) foreach (int side in new int[] { -1, 1 })
        {
            Sprites small = art; art = new Sprites(size); Under u = (Under)v[0]; Glass g = (Glass)v[2]; string want = "sign" + (side < 0 ? v[3] : v[4]), who = u + " " + v[1] + (g == Glass.None ? "" : g.ToString()) + (side < 0 ? " facing left" : " facing right") + ", size " + size + ": "; Sim s = new Sim(3); int off = 0; HashSet<string> k = new HashSet<string>(), t = new HashSet<string>(), tool = new HashSet<string>();
            s.Run(300, 0, 0); s.Run(300, 9 * side, 0); s.Run(1500, 0, 0);
            s.Seen = delegate(Sim q, Look l) { k.Add(Kind(l)); string n = l.Tool ?? "nothing_x"; int cutAt = n.IndexOf('_'); string stem = n.Substring(0, cutAt).TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'); tool.Add(n.Substring(0, cutAt)); t.Add(stem + (char.IsDigit(n[cutAt + 1]) ? "_air" : n.Substring(cutAt))); Sprite z = art[l.Sprite]; if (l.Tool != null && !art.All.ContainsKey(l.Tool)) off += 1000; if (!OnPoint(l) && Kind(l) != "coil" && Kind(l) != "lift" || l.Tool == null || l.SX != l.X + (l.Right ? -z.HX : z.HX) || l.SY != l.Y + z.HY) off++; };
            s.On = u; s.C.Way = (string)v[1]; s.C.Glass = g; s.Run(8000, 0, 0); string rest = Kinds(k), restT = Kinds(t); int moving = tool.Count; tool.Clear(); s.Run(800, 1.3 * side, 0); string walk = Kinds(k), walkT = Kinds(t); s.Run(300, 9 * side, 0); k.Clear(); t.Clear(); s.Run(700, 9 * side, -4); string fly = Kinds(k), flyT = Kinds(t);
            long at = s.T; while (Air(s.L.Sprite) && s.T - at < 3000) s.Step(0, 0); long lands = s.T - at; s.Run(400, 0, 0); k.Clear(); t.Clear(); string click = "", clickT = "";
            if (u != Under.Size) { s.Press(); s.Step(0, 0); s.Step(0, 0); s.Step(0, 0); s.Down = false; s.Step(0, 0); s.Step(0, 0); click = Kinds(k); clickT = Kinds(t); s.Run(800, 0, 0); s.Run(500, 9 * side, 0); k.Clear(); t.Clear(); s.Press(); s.Step(0, 0); s.Step(0, 0); click += "/" + Kinds(k); s.Down = false; s.Run(700, 0, 0); }
            bool clicked = u == Under.Size || (g != Glass.None ? click.StartsWith(g == Glass.In ? "holdin/" : g == Glass.Out ? "holdout/" : "hold/") && clickT == want + "_hand" : click.StartsWith("bow strike/") && clickT == want + "_back") && click.EndsWith("/hit"), alive = u == Under.Busy ? moving == 7 : u == Under.Work ? moving == 8 : u == Under.No ? moving == 3 : moving == 1;
            if (!(rest == "hold holdblink" && restT == want + "_hand" && walk.Contains("holdwalk") && !walk.Contains("fly") && walkT == want + "_hand" && fly == "fly" && flyT == want + "_air" && lands < 450 && clicked && alive && off == 0)) Check(false, who + string.Join(" | ", new string[] { rest, restT, walk, walkT, fly, flyT, "lands " + lands, click, clickT, "pictures " + moving, "off " + off }));
            else if (size == 32 && side < 0) Check(true, who + "in his wing sitting and walking, in his claw flying, sits " + lands + " ms after he stops, beak always on the point" + (moving > 1 ? ", moving picture" : ""));
            s.Seen = null; s.On = Under.Plain; s.Step(0, 0); bool gone = s.L.Tool == null && s.L.Sprite == "sit" && OnPoint(s.L); s.On = u; s.Run(200, 9, 0); s.On = Under.Plain; s.Step(9, 0); gone &= s.L.Tool == null && Kind(s.L) == "fly" && OnPoint(s.L); if (!gone) Check(false, who + "still holds it after leaving"); art = small;
        }
        Sprite sign = art["signplus0_hand"], lens = art["signin0_hand"]; Console.WriteLine("  the glass itself is as wide as a sign: " + Disc("signplus0_hand") + " and " + Disc("signin0_hand") + " px; in the air " + Disc("signplus0_6") + " and " + Disc("signin0_6")); Check(Math.Abs(Disc("signplus0_hand") - Disc("signin0_hand")) <= 1 && Math.Abs(Disc("signplus0_6") - Disc("signin0_6")) <= 1, "magnifying glass and signs are the same size");
        Sim c = Hold(5, true, true); c.On = Under.Zoom; c.C.Glass = Glass.In; c.Run(500, 6, 0); Check(c.C.Carrying && c.L.Tool == null, "carrying something across a zoomable picture: keeps carrying");
        if (zoomOnly) return;
        foreach (int side in new int[] { -1, 1 })
        {
            string who = side < 0 ? "facing left" : "facing right"; Func<Under, Sim> at = delegate(Under u) { Sim q = new Sim(4); q.Run(300, 0, 0); q.Run(300, 9 * side, 0); q.Run(1500, 0, 0); q.On = u; return q; }; HashSet<string> k = new HashSet<string>(); int off = 0;
            Sim s = at(Under.Cross); s.Seen = delegate(Sim q, Look l) { k.Add(Kind(l)); double d = Math.Sqrt(BeakX(l) * BeakX(l) + BeakY(l) * BeakY(l)); if (l.Tool != "cross" || l.SX != 0 || l.SY != 0 || Math.Abs(d - 8.2) > 1) off++; }; s.Run(4000, 0, 0); s.Run(700, 1.3 * side, 0); s.Run(400, 9 * side, 5); s.Run(1000, 0, 0); s.Press(); s.Run(400, 0, 0); s.Run(600, 3, 2); bool grab = s.C.Carrying; s.Down = false; s.Run(400, 0, 0); string got = Kinds(k);
            Check(off == 0 && !grab && got.Contains("sit") && got.Contains("walk") && got.Contains("fly") && !got.Contains("strike") && !got.Contains("bow"), "precision, " + who + ": the cross is exactly on the point, its end in his beak; clicking and dragging never cover it (" + got + ")");
            s = at(Under.Up); off = 0; s.Seen = delegate(Sim q, Look l) { k.Add(Kind(l)); if (!OnPoint(l)) off++; if (Kind(l) == "fly" && !l.Sprite.StartsWith("fly12_")) off += 100; }; s.Run(4000, 0, 0); s.Run(700, 1.3 * side, 0); s.Run(400, 9 * side, 5); s.Run(1000, 0, 0); got = Kinds(k); Check(off == 0 && got.Contains("sky skyblink skywalk") && got.Contains("fly"), "up arrow, " + who + ": beak straight up, sitting, walking and flying (" + got + ")");
            s = at(Under.Pen); off = 0; HashSet<string> d2 = new HashSet<string>(); s.Seen = delegate(Sim q, Look l) { k.Add(Kind(l)); d2.Add(l.Drop); if (l.DX != 0 || l.DY != 0 || BeakX(l) != -6 * (l.Right ? 1 : -1) || BeakY(l) != -9) off++; }; s.Run(4000, 0, 0); s.Run(400, 9 * side, 5); s.Run(1000, 0, 0); s.Press(); s.Run(900, 2, 1); grab = s.C.Carrying; s.Down = false; s.Run(400, 0, 0); got = Kinds(k); Check(off == 0 && !grab && !got.Contains("strike") && d2.Contains("quill1"), "handwriting, " + who + ": the nib of his feather is on the point, and it sways while he writes (" + got + ")");
            s = at(Under.Grab); off = 0; s.Seen = delegate(Sim q, Look l) { k.Add(Kind(l)); if (!OnPoint(l)) off++; }; s.Run(3000, 0, 0); got = Kinds(k); s.C.Beak = true; s.Press(); s.Step(0, 0); bool holds = s.C.Carrying; s.Run(600, 9 * side, 0); string pull = Kinds(k); s.Down = false; s.Run(1500, 0, 0); k.Clear(); s.Run(300, 9 * side, 0); s.Step(9 * side, 0); string legs = s.L.Tool ?? "-";
            Check(off == 0 && got == "claw" && holds && pull.Contains("jab") && !s.C.Carrying && legs.StartsWith("talons"), "hand, " + who + ": shows an open claw, takes hold the moment you press, lets go after; flies with his feet out (" + legs + ")");
            s = at(Under.Link); off = 0; s.C.May.Initialize(); for (int i = 0; i < 23; i++) s.C.May[i] = false; s.Seen = delegate(Sim q, Look l) { k.Add(Kind(l)); }; s.Run(2000, 0, 0); Check(k.Contains("ready") && !k.Contains("sit"), "link, " + who + ": leans in, ready to peck");
            s = at(Under.Help); s.Seen = delegate(Sim q, Look l) { if (q.C.Acting) off++; }; s.Run(120000, 0, 0); Check(off == 0, "no idle games while he is holding something, " + who);
        }
    }
    static void Signs()                                                 // Windows' own drag signs, loaded the way Windows loads them
    {
        System.Reflection.BindingFlags f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; System.Reflection.MethodInfo of = typeof(Mouse).GetMethod("OfShape", f); IntPtr ole = GetModuleHandleW("ole32.dll"); if (ole == IntPtr.Zero) ole = LoadLibraryExW("ole32.dll", IntPtr.Zero, 0); string got = "";
        for (int id = 1; id <= 7; id++) { IntPtr c = LoadCursorW(ole, new IntPtr(id)); Mouse m = new Mouse(); got += id + "=" + of.Invoke(m, new object[] { c }) + (id == 1 ? "/" + Take(c) : "") + " "; }
        Check(got.StartsWith("1=None/No 2=Move 3=Copy 4=Move "), "Windows' own drag signs: " + got); int wrong = 0; Mouse n = new Mouse(); foreach (int id in Native.Ids) if ((Sign)of.Invoke(n, new object[] { Native.LoadCursor(IntPtr.Zero, id) }) != Sign.None) wrong++; Check(wrong == 0, "no ordinary pointer is taken for one");
        foreach (Sign want in new Sign[] { Sign.Move, Sign.Copy, Sign.No })     // the painter: covers the sign while he carries, and lets go afterwards
        {
            Director d = new Director(32, 1); d.Crow.Beak = d.Crow.Signs = true; Mouse m = new Mouse(); m.Visible = true; m.X = Cursor.Position.X; m.Y = Cursor.Position.Y; int bare = 0; bool on = false, tool = false; long now = 0; try
            {
                for (; now < 600; now += 15) d.Frame(m, now); m.Pressed = m.Down = m.Grab = true; d.Frame(m, now += 15); m.Pressed = false;
                for (int k = 0; k < 60; k++) { m.X += 5; m.Over = want == Sign.No ? Under.No : Under.Other; m.DragSign = want != Sign.No; m.Visible = want == Sign.No; m.Sign = want; Look l = d.Frame(m, now += 15); if (k > 2 && d.Crow.Carrying && want != Sign.No && !d.Covering) bare++; tool |= l.Tool != null; on |= d.Covering; }
                m.Down = m.Grab = false; for (int k = 0; k < 6; k++) { d.Frame(m, now += 15); if (want != Sign.No && !d.Covering) bare++; } m.Over = Under.Plain; m.DragSign = false; m.Visible = true; m.Sign = Sign.None; for (int k = 0; k < 40; k++) d.Frame(m, now += 15); Check(bare == 0 && (on || want == Sign.No) && tool == (want != Sign.Move) && !d.Covering, "carrying with Windows' " + want + " sign: " + (want == Sign.No ? "" : "covered from the start until it is gone, ") + (tool ? "he shows his own sign" : "no sign needed") + ", normal pointer afterwards");
            }
            finally { d.Dispose(); Native.RestoreAll(); }
        }
        Director e = new Director(32, 1); try { Mouse m = new Mouse(); m.X = Cursor.Position.X; m.Y = Cursor.Position.Y; m.Visible = m.Own = true; m.Over = Under.Zoom; m.Glass = Glass.In; e.Frame(m, 0); e.Frame(m, 15); bool on = e.Covering; e.Yield(); Check(on && !e.Covering, "lets go of the pointer when the lock screen or an administrator prompt takes over"); } finally { e.Dispose(); Native.RestoreAll(); }
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n); [DllImport("user32.dll")] static extern IntPtr LoadCursorW(IntPtr m, IntPtr id);
    static double Disc(string n)                                      // across the round part: its longest row or column, whichever the handle is not in
    { Sprite s = art[n]; int col = 0, row = 0; for (int x = 0; x < s.W; x++) { int c = 0; for (int y = 0; y < s.H; y++) if ((s.Px[y * s.W + x] >> 24 & 255) > 127) c++; col = Math.Max(col, c); } for (int y = 0; y < s.H; y++) { int c = 0; for (int x = 0; x < s.W; x++) if ((s.Px[y * s.W + x] >> 24 & 255) > 127) c++; row = Math.Max(row, c); } return Math.Min(col, row); }
    // ---- pointers that apps bring along
    static List<IntPtr> Inside(string file, List<string> names, int size)
    {
        List<IntPtr> l = new List<IntPtr>(); string end = Path.GetExtension(file).ToLower(); if (end == ".cur" || end == ".ani") { IntPtr c = LoadImageW2(IntPtr.Zero, file, 2, size, size, 0x10); if (c != IntPtr.Zero) { l.Add(c); names.Add(Path.GetFileNameWithoutExtension(file)); } return l; }
        IntPtr m = LoadLibraryExW(file, IntPtr.Zero, 0x22); if (m == IntPtr.Zero) return l; List<IntPtr> ids = new List<IntPtr>(); List<string> named = new List<string>(); EnumResourceNamesW(m, new IntPtr(12), delegate(IntPtr a, IntPtr b, IntPtr n, IntPtr p) { if ((ulong)n.ToInt64() < 65536) ids.Add(n); else named.Add(Marshal.PtrToStringUni(n)); return true; }, IntPtr.Zero);
        foreach (IntPtr id in ids) { IntPtr c = LoadImageW(m, id, 2, size, size, 0); if (c != IntPtr.Zero) { l.Add(c); names.Add(id.ToString()); } } foreach (string n in named) { IntPtr c = LoadImageW2(m, n, 2, size, size, 0); if (c != IntPtr.Zero) { l.Add(c); names.Add(n.Replace(' ', '_')); } } return l;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "LoadImageW")] static extern IntPtr LoadImageW2(IntPtr m, string name, uint type, int w, int h, uint flags);
    static void Prints(string[] a)                                      // out.txt size files...: one line per pointer: file name hotspot width/height pattern
    {
        List<string> o = new List<string>(); int size = int.Parse(a[2]);
        for (int i = 3; i < a.Length; i++) { List<string> names = new List<string>(); List<IntPtr> l = Inside(a[i], names, size); for (int k = 0; k < l.Count; k++) { double wide; byte[] p = Known.Print(Mouse.Ink(l[k], size, size, Color.White, 128), out wide); string hex = ""; if (p != null) foreach (byte b in p) hex += b.ToString("x"); o.Add(Path.GetFileName(a[i]) + " " + names[k] + " " + wide.ToString("0.000") + " " + (hex == "" ? "-" : hex)); Native.DestroyCursor(l[k]); } }
        File.WriteAllLines(a[1], o.ToArray()); Console.WriteLine("  " + o.Count + " pointers");
    }
    static void KnownTest(string truth)                                 // truth.txt: file|name|what he should take it for
    {
        int right = 0, all = 0, wrong = 0; string bad1 = ""; Dictionary<string, Dictionary<string, string>> want = new Dictionary<string, Dictionary<string, string>>(); foreach (string line in File.ReadAllLines(truth)) { string[] p = line.Split('|'); if (!want.ContainsKey(p[0])) want[p[0]] = new Dictionary<string, string>(); want[p[0]][p[1]] = p[2]; }
        foreach (int size in new int[] { 32, 48, 64 }) foreach (KeyValuePair<string, Dictionary<string, string>> f in want)
        {
            List<string> names = new List<string>(); List<IntPtr> l = Inside(f.Key, names, size); for (int k = 0; k < l.Count; k++) { string w; if (!f.Value.TryGetValue(names[k], out w)) w = "Other"; Mouse m = new Mouse(); string got = Take(l[k]); all++; if (got == w || (got == "Busy" || got == "Work") && (w == "Busy" || w == "Work")) right++; else { wrong++; bad1 += "\n      " + Path.GetFileName(f.Key) + " " + names[k] + " at " + size + ": " + got + ", not " + w; } Native.DestroyCursor(l[k]); }
        }
        Check(wrong == 0, right + " of " + all + " app pointers at three sizes are taken for what they are" + (bad1.Length > 3000 ? bad1.Substring(0, 3000) : bad1));
    }
    static string Take(IntPtr c) { System.Reflection.BindingFlags f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; Mouse m = new Mouse(); typeof(Mouse).GetMethod("Look", f).Invoke(m, new object[] { c }); Glass g = (Glass)typeof(Mouse).GetField("seenGlass", f).GetValue(m); return g != Glass.None ? "Zoom" + g : typeof(Mouse).GetField("seenKind", f).GetValue(m) + "" + typeof(Mouse).GetField("seenWay", f).GetValue(m); }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryExW(string f, IntPtr h, uint flags);
    delegate bool EnumName(IntPtr m, IntPtr type, IntPtr name, IntPtr p);
    [DllImport("kernel32.dll")] static extern bool EnumResourceNamesW(IntPtr m, IntPtr type, EnumName f, IntPtr p);
    [DllImport("user32.dll")] static extern IntPtr LoadImageW(IntPtr m, IntPtr name, uint type, int w, int h, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadCursorFromFileW(string f);
    static Glass Ask(IntPtr c) { string t = Take(c); return t.StartsWith("Zoom") ? (Glass)Enum.Parse(typeof(Glass), t.Substring(4)) : Glass.None; }
    static void Glasses(string[] files)
    {
        foreach (string f in files) if (f != "glasses")
        {
            IntPtr m = LoadLibraryExW(f, IntPtr.Zero, 0x22); List<IntPtr> ids = new List<IntPtr>(); EnumResourceNamesW(m, new IntPtr(12), delegate(IntPtr a, IntPtr b, IntPtr n, IntPtr p) { if (n.ToInt64() < 65536) ids.Add(n); return true; }, IntPtr.Zero); ids.Sort(delegate(IntPtr a, IntPtr b) { return a.ToInt64().CompareTo(b.ToInt64()); });
            string got = ""; foreach (int size in new int[] { 32, 48, 64 }) { string one = ""; foreach (IntPtr id in ids) { IntPtr c = LoadImageW(m, id, 2, size, size, 0); if (c == IntPtr.Zero) continue; Glass g = Ask(c); if (g != Glass.None) { one += " " + id + "=" + g; Native.ICONINFO i; Native.GetIconInfo(c, out i); if (size == 32) one += "@" + i.xHotspot + "," + i.yHotspot; Native.DeleteObject(i.hbmMask); Native.DeleteObject(i.hbmColor); } Native.DestroyCursor(c); } got += (got == "" ? "" : " | ") + size + ":" + one; }
            string[] by = got.Split('|'); bool fine = true; foreach (string q in by) { string[] v = q.Trim().Split(' '); fine &= v.Length == 3 && v[1].Contains("=In") && v[2].Contains("=Out"); } Check(ids.Count > 5 && fine, Path.GetFileName(f) + ", " + ids.Count + " pointers, magnifiers found: " + got);
        }
        int wrong = 0, all = 0; string names = ""; foreach (string f in Directory.GetFiles(Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\Cursors", "*.cur")) { IntPtr c = LoadCursorFromFileW(f); if (c == IntPtr.Zero) continue; all++; if (Ask(c) != Glass.None) { wrong++; names += Path.GetFileName(f) + " "; } Native.DestroyCursor(c); }
        Check(all > 20 && wrong == 0, "none of Windows' own " + all + " pointers is taken for one " + names); wrong = 0;
        foreach (int id in new int[] { 32512, 32513, 32514, 32515, 32516, 32642, 32643, 32644, 32645, 32646, 32648, 32649, 32650, 32651 }) if (Ask(Native.LoadCursor(IntPtr.Zero, id)) != Glass.None) wrong++; Check(wrong == 0, "nor any pointer that is in use now, the crow included");
        string miss = ""; int tries = 0, tiny = 0;                                 // smooth ones other programs may draw: sizes, thickness, handle on any corner, light on dark
        foreach (int n in new int[] { 24, 32, 48, 64, 96 }) foreach (double thick in new double[] { 1.6, 2.6 }) foreach (int way in new int[] { 45, 135, 225, 315 }) foreach (bool light in new bool[] { false, true }) foreach (string what in new string[] { "In", "Out", "Empty", "ring", "ringplus", "target", "face", "stem", "square" })
            using (Bitmap b = new Bitmap(n, n, PixelFormat.Format32bppArgb)) using (Graphics g = Graphics.FromImage(b))
            {
                float k = n / 32f, r = 8.2f * k, a = (float)(way * Math.PI / 180), dx = (float)Math.Cos(a), dy = (float)Math.Sin(a), x = n / 2f - dx * 5 * k, y = n / 2f - dy * 5 * k; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; Color ink = light ? Color.White : Color.Black;
                using (Pen p = new Pen(ink, (float)thick * k)) using (Pen bar = new Pen(ink, 1.8f * k))
                {
                    if (what == "square") g.DrawRectangle(p, x - r, y - r, 2 * r, 2 * r); else g.DrawEllipse(p, x - r, y - r, 2 * r, 2 * r); bool handle = what == "In" || what == "Out" || what == "Empty" || what == "square"; if (handle) g.DrawLine(p, x + dx * r, y + dy * r, x + dx * (r + 9 * k), y + dy * (r + 9 * k));
                    if (what == "stem") { g.DrawLine(p, x + dx * r, y + dy * r, x + dx * (r + 8 * k), y + dy * (r + 8 * k)); g.DrawLine(p, x - dx * r, y - dy * r, x - dx * (r + 4 * k), y - dy * (r + 4 * k)); g.DrawLine(p, x + dy * r, y - dx * r, x + dy * (r + 4 * k), y - dx * (r + 4 * k)); }
                    if (what == "In" || what == "ringplus" || what == "Out" || what == "square") g.DrawLine(bar, x - 4 * k, y, x + 4 * k, y); if (what == "In" || what == "ringplus") g.DrawLine(bar, x, y - 4 * k, x, y + 4 * k); if (what == "target") { g.DrawLine(bar, x - r * 1.5f, y, x + r * 1.5f, y); g.DrawLine(bar, x, y - r * 1.5f, x, y + r * 1.5f); } if (what == "face") { g.DrawEllipse(bar, x - 4 * k, y - 3 * k, k, k); g.DrawEllipse(bar, x + 3 * k, y - 3 * k, k, k); }
                }
                IntPtr c = b.GetHicon(); string got = Ask(c).ToString(), want = what == "In" || what == "Out" || what == "Empty" ? what : "None"; Native.DestroyCursor(c); tries++; if (got != want) if (n < 32) tiny++; else miss += what + "/" + n + "/" + thick + "/" + way + (light ? "/light" : "") + "=" + got + " ";
            }
        Check(miss == "", tries + " drawn ones: smooth, five sizes, thick and thin, handle on any corner, light and dark, and look-alikes (" + tiny + " of 144 smaller than any Windows pointer are misread) " + (miss.Length > 900 ? miss.Substring(0, 900) : miss));
    }
    // Chrome's own magnifying glasses, shown by another program under the resting mouse; movement and click are pretended.
    static void ZoomLive(string zoomer, string dll, string dir)
    {
        for (int go = 0; go < 6; go++)
        {
            if (!Resting(2500, 9000)) continue; Point home = Cursor.Position; Rectangle s = Screen.FromPoint(home).Bounds, r = new Rectangle(Math.Max(s.X, Math.Min(s.Right - 200, home.X - 100)), Math.Max(s.Y, Math.Min(s.Bottom - 200, home.Y - 100)), 200, 200);
            ProcessStartInfo i = new ProcessStartInfo(zoomer, r.X + " " + r.Y + " 200 200 \"" + dll + "\" 50129 50130"); i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = i.RedirectStandardInput = true;
            Process z = Process.Start(i); z.StandardOutput.ReadLine(); Thread.Sleep(150); if (!OnTopOf(z)) { z.Kill(); z.WaitForExit(); Console.WriteLine("  another window lies over the test window, again"); continue; } Director d = new Director(Sprites.WantedPointer(), 1); Mouse m = new Mouse(); Process film = null; string log = "", poses = ""; bool was = false, quiet = true; int bare = 0, frames = 0, late = 0; double worst = 0, sum = 0; Stopwatch w = new Stopwatch(), one = new Stopwatch(); bool back = false, stuck = false;
            try
            {
                m.Read(); d.Frame(m, 0); film = Film(dir, r); z.StandardInput.WriteLine("go"); w.Start();
                while (w.ElapsedMilliseconds < 2900)
                {
                    long now = w.ElapsedMilliseconds; if (!m.Read()) continue; if (Math.Abs(m.X - home.X) > 1 || Math.Abs(m.Y - home.Y) > 1) { quiet = false; Forget(film, dir); break; } bool down = now > 800 && now < 900; m.Pressed = down && !was; was = down; m.Down = m.Grab = down;
                    double a = Math.Max(0, Math.Min(1, (now - 1750) / 500.0)); m.X += (int)(Math.Sin(a * Math.PI * 2) * 45); m.Y -= (int)(Math.Sin(a * Math.PI) * 18);
                    if (!log.EndsWith(m.Glass + " ")) log += m.Glass + " "; one.Restart(); Look l = d.Frame(m, now + 1000); one.Stop(); frames++; if (m.Glass != Glass.None) { sum += one.Elapsed.TotalMilliseconds; late++; worst = Math.Max(worst, one.Elapsed.TotalMilliseconds); if (!d.Covering) bare++; } else if (d.Covering) stuck = true;
                    string k = Kind(l) + (l.Tool == null ? "" : "+" + l.Tool); if (!poses.EndsWith(" " + k)) poses += " " + k; Application.DoEvents(); Thread.Sleep(d.Covering ? 8 : 13);
                }
                Native.CURSORINFO c = new Native.CURSORINFO(); c.cbSize = Marshal.SizeOf(c); Native.GetCursorInfo(ref c); back = c.flags == 1 && !d.Covering;
            }
            finally { if (quiet && w.IsRunning) { m.Read(); m.Over = Under.Zoom; m.Glass = Glass.In; m.Own = true; d.Frame(m, 9000); bool on = d.Covering; d.Yield(); Check(on && !d.Covering, "lets go of the pointer when the lock screen or an administrator prompt takes over"); } d.Dispose(); Native.RestoreAll(); if (film != null) film.WaitForExit(9000); if (!quiet || !z.WaitForExit(4000)) { z.Kill(); z.WaitForExit(); } }
            if (!quiet) { Console.WriteLine("  the real mouse moved, again"); continue; }
            Console.WriteLine("  saw: " + log + "|" + poses); Check(log == "None In Out In None ", "reads another program's magnifying glass as it changes"); Check(bare == 0 && !stuck, "covers it whenever it is there and never otherwise"); Check(poses.Contains("holdin+signin0_hand") && poses.Contains("hold+signout0_hand") && poses.Contains("fly+signin0_"), "holds it at rest, leans in on the click, flies with it");
            Check(back, "the normal pointer is back afterwards"); Console.WriteLine("  painting takes " + (sum / late).ToString("0.0") + " ms, slowest " + worst.ToString("0.0") + " ms, " + frames + " frames"); return;
        }
        Check(false, "no quiet moment");
    }
    // Pointers that belong to an app, shown by another program under the resting mouse: does he take their place each time?
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w, out int pid);
    static bool OnTopOf(Process z) { int pid; GetWindowThreadProcessId(WindowFromPoint(Cursor.Position), out pid); return pid == z.Id; }      // is that program's window really the one under the mouse?
    static void AppLive(string zoomer, string dll, string dir)
    {
        string[] ids = "50110 50111 50112 50113 50114 50115 50117 50123 50127 50128".Split(' '); string[] want = "Alias signalias0,Plain -,Size signwe0,Copy signplus0,Grab claw,Grab claw,Pan signmove0,Pan signs0,Size signns0,Text -".Split(',');
        for (int go = 0; go < 6; go++)
        {
            if (!Resting(2500, 9000)) continue; Point home = Cursor.Position; Rectangle s = Screen.FromPoint(home).Bounds, r = new Rectangle(Math.Max(s.X, Math.Min(s.Right - 200, home.X - 100)), Math.Max(s.Y, Math.Min(s.Bottom - 200, home.Y - 100)), 200, 200);
            ProcessStartInfo i = new ProcessStartInfo(zoomer, "cycle " + r.X + " " + r.Y + " 200 200 300 \"" + dll + "\" " + string.Join(" ", ids)); i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = i.RedirectStandardInput = true;
            Process z = Process.Start(i); z.StandardOutput.ReadLine(); Thread.Sleep(150); if (!OnTopOf(z)) { z.Kill(); z.WaitForExit(); Console.WriteLine("  another window lies over the test window, again"); continue; } Director d = new Director(Sprites.WantedPointer(), 1); Mouse m = new Mouse(); Process film = null; bool quiet = true, back = false; int bare = 0, frames = 0; List<string> saw = new List<string>(); Stopwatch w = new Stopwatch();
            try
            {
                m.Read(); d.Frame(m, 0); film = Film(dir, r); z.StandardInput.WriteLine("go"); w.Start();
                while (w.ElapsedMilliseconds < 3350)
                {
                    long now = w.ElapsedMilliseconds; if (!m.Read()) continue; if (Math.Abs(m.X - home.X) > 1 || Math.Abs(m.Y - home.Y) > 1) { quiet = false; Forget(film, dir); break; } m.Down = m.Pressed = false; Look l = d.Frame(m, now + 1000); frames++; if (m.Id == 0 && !d.Covering) bare++;
                    string k = m.Over + " " + (l.Tool != null ? l.Tool.Split('_')[0] : l.Sprite.StartsWith("claw") ? "claw" : "-") + (m.Own ? "" : " (Windows)"); if (saw.Count == 0 || saw[saw.Count - 1] != k) saw.Add(k); Application.DoEvents(); Thread.Sleep(d.Covering ? 8 : 13);
                }
                Native.CURSORINFO c = new Native.CURSORINFO(); c.cbSize = Marshal.SizeOf(c); Native.GetCursorInfo(ref c); back = c.flags == 1 && !d.Covering;
            }
            finally { d.Dispose(); Native.RestoreAll(); if (film != null) film.WaitForExit(9000); if (!quiet || !z.WaitForExit(4000)) { z.Kill(); z.WaitForExit(); } }
            if (!quiet) { Console.WriteLine("  the real mouse moved, again"); continue; }
            Console.WriteLine("  saw: " + string.Join(", ", saw.ToArray())); saw.RemoveAll(delegate(string q) { return q.EndsWith("(Windows)"); }); List<string> need = new List<string>(); foreach (string q in want) if (need.Count == 0 || need[need.Count - 1] != q) need.Add(q);
            Check(string.Join(",", saw.ToArray()) == string.Join(",", need.ToArray()), "takes the place of each of " + ids.Length + " pointers of another program, with the right prop"); Check(bare <= 1 && back, "the app's own picture is never left showing (" + bare + " of " + frames + " frames); the normal pointer is back afterwards"); return;
        }
        Check(false, "no quiet moment");
    }
    delegate bool EachWindow(IntPtr w, IntPtr p); [DllImport("user32.dll")] static extern bool EnumWindows(EachWindow f, IntPtr p); [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w, out Rectangle r); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr w, System.Text.StringBuilder s, int n); [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr w, int i); [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr w); [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
    static void Edges(string zoomer)
    {
        System.Reflection.MethodInfo top = typeof(Mouse).GetMethod("OnTop", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); Point c = Cursor.Position; Rectangle s = Screen.FromPoint(c).Bounds; int x = c.X < s.X + s.Width / 2 ? s.Right - 420 : s.X + 40, y = s.Y + 120;
        ProcessStartInfo i = new ProcessStartInfo(zoomer, "edge " + x + " " + y + " 360 260"); i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = true; Process z = Process.Start(i); z.StandardOutput.ReadLine(); Thread.Sleep(250); string got = ""; Stopwatch w = Stopwatch.StartNew(); int n = 0;
        foreach (int[] p in new int[][] { new int[] { 180, 2, 1 }, new int[] { 3, 2, 1 }, new int[] { 356, 2, 1 }, new int[] { 180, 257, 0 }, new int[] { 3, 130, 0 }, new int[] { 356, 130, 0 }, new int[] { 180, 18, 0 }, new int[] { 180, 130, 0 }, new int[] { 4, 256, 0 } }) { Mouse m = new Mouse(); m.X = x + p[0]; m.Y = y + p[1]; bool a = (bool)top.Invoke(m, null); n++; got += p[0] + "," + p[1] + "=" + (a ? "top" : "-") + (a == (p[2] == 1) ? " " : "(WRONG) "); }
        double ms = w.Elapsed.TotalMilliseconds / n; z.WaitForExit(); Check(!got.Contains("WRONG"), "an ordinary window tells which edge is its top: " + got + "(" + ms.ToString("0.0") + " ms each)");
        Dictionary<string, string> kinds = new Dictionary<string, string>(); EnumWindows(delegate(IntPtr h, IntPtr q)       // only asks open windows which part a dot belongs to; nothing in them is read or changed
        {
            Rectangle r; if (!Native.IsWindowVisible(h) || IsIconic(h) || IsZoomed(h) || (GetWindowLongW(h, -16) & 0x40000) == 0 || !GetWindowRect(h, out r)) return true; int right = r.Width, bottom = r.Height; System.Text.StringBuilder b = new System.Text.StringBuilder(99); GetClassNameW(h, b, 99); if (kinds.ContainsKey(b.ToString()) || right - r.X < 200 || bottom - r.Y < 150) return true;
            string parts = ""; foreach (Point p in new Point[] { new Point((r.X + right) / 2, r.Y + 1), new Point((r.X + right) / 2, r.Y + 3), new Point((r.X + right) / 2, bottom - 3) }) { IntPtr a; Native.SendMessageTimeoutW(h, 0x84, IntPtr.Zero, new IntPtr((p.Y & 0xFFFF) << 16 | p.X & 0xFFFF), 2, 60, out a); parts += a.ToInt32() + " "; } kinds[b.ToString()] = parts; return true;
        }, IntPtr.Zero);
        foreach (KeyValuePair<string, string> k in kinds) Console.WriteLine("  open window of kind " + k.Key + ": top edge, 2 px lower, bottom edge = " + k.Value + "(12 = top, 15 = bottom)");
    }
    static void Labels(string shell, string folder)                     // genuine folder drags (Shell.exe, own window, no real mouse button): does he read Windows' label?
    {
        foreach (string[] v in new string[][] { new string[] { "1 from from/note.txt a", "Copy" }, new string[] { "2 from from/note.txt b", "Move" }, new string[] { "4 from from/note.txt c", "Move" }, new string[] { "2 . to d", "Move" } })
        {
            string got = "", tail = ""; double worst = 0; for (int tries = 0; tries < 4; tries++)
            {
                ProcessStartInfo i = new ProcessStartInfo(shell, "\"" + folder + "\" " + v[0]); i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = true; Mouse m = new Mouse(); m.Dragging = true; Dictionary<string, int> seen = new Dictionary<string, int>(); Stopwatch t = new Stopwatch();
                using (Process p = Process.Start(i)) { while (!p.HasExited) { t.Restart(); m.Read(); worst = Math.Max(worst, t.Elapsed.TotalMilliseconds); int c; string k = m.Sign.ToString(); seen.TryGetValue(k, out c); seen[k] = c + 1; Thread.Sleep(12); } tail = p.StandardOutput.ReadToEnd(); }
                if (!tail.Contains("moved: False")) { got = "mouse in use"; continue; } got = ""; foreach (KeyValuePair<string, int> k in seen) if (k.Key != "None") got += k.Key + " x" + k.Value + " "; int looks = 0; foreach (int k0 in seen.Values) looks += k0; if (looks < 20) { got = "the artificial drag ended at once"; continue; } break;
            }
            Check(got.StartsWith(v[1]) && got.Split(' ').Length <= 3, "folder label, expected " + v[1] + ": " + got + " (slowest look " + worst.ToString("0.0") + " ms)");
        }
    }
    static void Show(string file)                                       // one little film per idea, 6.6 s each: panel time x y down pose right X Y held sign SX SY drop DX DY shed hx hy mark
    {
        List<string> o = new List<string>();
        for (int panel = 0; panel < 7; panel++)
        {
            Sim s = new Sim(40 + panel); s.C.Beak = true; s.C.Signs = panel == 0; s.C.Happy = panel == 1; s.C.Stretch = panel == 2; s.C.Tires = panel == 3; s.C.Feathers = panel == 4; if (panel == 5) s.C.Stretch = true; int n = 0, mark = 0; bool film = false; long t0 = 0;
            s.Seen = delegate(Sim q, Look l) { if (!film || q.T - t0 > 6600 || n++ % 2 != 0) return; Sprite z = art[l.Sprite]; o.Add(string.Join(" ", new object[] { panel, q.T - t0, (int)Math.Round(q.X), (int)Math.Round(q.Y), q.Down ? 1 : 0, l.Sprite, l.Right ? 1 : 0, l.X, l.Y, q.C.Carrying ? 1 : 0, l.Tool ?? "-", l.SX, l.SY, l.Drop ?? "-", l.DX, l.DY, q.C.Shed, l.X + (l.Right ? -z.HX : z.HX), l.Y + z.HY, mark })); };
            Action roll = delegate { film = true; t0 = s.T; }; Action<double, double, int> go = delegate(double x, double y, int ms) { double x0 = s.X, y0 = s.Y; int k = ms / 15; for (int i = 1; i <= k; i++) { double e = i / (double)k; e = e * e * (3 - 2 * e); s.Step(x0 + (x - x0) * e - s.X, y0 + (y - y0) * e - s.Y); } };
            if (panel == 2)
            {
                s.X = 230; s.Y = 90; s.Run(400, 0, 0); roll(); go(150, 120, 500); s.On = Under.Size; s.Run(250, 0, 0); s.Press(); s.Run(200, 0, 0); go(250, 120, 2300); s.Run(500, 0, 0); go(185, 120, 1500); s.Run(300, 0, 0); s.Down = false; s.On = Under.Plain; s.Run(1500, 0, 0); continue;
            }
            if (panel == 5)
            {
                s.X = 40; s.Y = 70; s.Run(400, 0, 0); roll(); go(150, 140, 520); s.On = Under.Size; s.C.Way = "ns"; s.C.UpDown = s.C.Top = true; s.Run(250, 0, 0); s.Press(); s.Run(200, 0, 0); go(150, 88, 1700); s.Run(500, 0, 0); go(150, 125, 1200); s.Run(300, 0, 0); s.Down = false; s.On = Under.Plain; s.Run(2200, 0, 0); continue;
            }
            if (panel == 6)
            {
                s.X = 292; s.Y = 200; s.Run(400, 0, 0); roll(); go(258, 172, 160); s.On = Under.Zoom; s.C.Glass = Glass.In; go(120, 118, 480); s.Run(900, 0, 0); s.Press(); s.Run(90, 0, 0); s.Down = false; mark = 1; s.Run(250, 0, 0); s.C.Glass = Glass.Out; s.Run(900, 0, 0); go(190, 125, 600); s.Run(800, 0, 0); s.Press(); s.Run(90, 0, 0); s.Down = false; mark = 2; s.Run(250, 0, 0); s.C.Glass = Glass.In; s.Run(2600, 0, 0); continue;
            }
            s.X = 200; s.Y = 90; s.Run(400, 0, 0); if (panel != 3) roll(); go(50, 130, 500); s.Run(150, 0, 0); s.Press(); s.Run(180, 0, 0); s.C.Sign = panel < 2 ? Sign.Move : Sign.None;
            if (panel == 0) { go(80, 100, 300); s.C.Sign = Sign.No; mark = 1; go(150, 95, 450); s.Run(1500, 0, 0); go(200, 100, 260); s.C.Sign = Sign.Copy; mark = 2; go(245, 125, 420); s.Run(1500, 0, 0); s.Down = false; mark = 3; s.Run(1600, 0, 0); }
            if (panel == 1) { go(150, 70, 450); go(240, 130, 450); s.Run(250, 0, 0); s.Down = false; mark = 3; s.Run(4800, 0, 0); }
            if (panel == 3) { for (int i = 0; i < 9; i++) go(i % 2 == 0 ? 250 : 50, i % 2 == 0 ? 90 : 125, 760); roll(); for (int i = 1; i < 10; i++) go(i % 2 == 0 ? 245 : 55, i % 2 == 0 ? 85 : 125, 760); }
            if (panel == 4) { go(150, 80, 500); s.Run(250, 0, 0); for (int i = 0; i < 9; i++) go(i % 2 == 0 ? 195 : 105, 80, 110); go(150, 80, 120); s.Run(5000, 0, 0); }
        }
        File.WriteAllLines(file, o.ToArray());
    }
    static string Row(object name, object t, Look l) { return string.Join("|", new object[] { name, t, l.Sprite, l.Right ? 1 : 0, l.X, l.Y, l.Tool ?? "-", l.SX, l.SY, l.Drop ?? "-", l.DX, l.DY }); }
    static void ShowActs(string file)                                   // each idle act as he really does it: label|ms|pose right X Y held SX SY extra DX DY
    {
        List<string> o = new List<string>(); for (int act = 0; act < Act.All.Length; act++)
        {
            Sim s = new Sim(act + 3); for (int i = 0; i < Act.All.Length; i++) s.C.May[i] = i == act; while (s.C.Doing != act || !s.C.Acting) s.Step(0, 0); long t0 = s.T; string last = "";
            for (int n = 0; n < 1200 && s.C.Acting; n++) { string r = Row(Act.All[act].Label, s.T - t0, s.L), look = s.L.ToString() + s.L.Drop + s.L.DX + "," + s.L.DY; if (look != last) o.Add(r); last = look; s.Step(0, 0); } o.Add(Row(Act.All[act].Label, s.T - t0, s.L));
        }
        File.WriteAllLines(file, o.ToArray());
    }
    static void ShowPointers(string file)                               // every pointer, sitting and flying
    {
        List<string> o = new List<string>(); foreach (string line in "Arrow Plain,Text Text,Link Link,Busy Busy,Working in the background Work,Precise selection Cross,Up arrow Up,Handwriting Pen,Help Help,Location Pin,Person Person,Not allowed No,Move Move,Resize sideways Size we,Resize up and down Size ns,Resize corner Size nwse,Resize other corner Size nesw,Zoom in Zoom + In,Zoom out Zoom + Out,Magnifier Zoom + Empty,Open hand Grab,Holding on Grab + + hold,Copy Copy,Shortcut Alias,Right-click menu Menu,Scroll any way Pan move,Scroll up Pan n,Scroll right Pan e".Split(','))
        {
            string[] w = line.Split(' '); int k = 0; while (k == 0 || !Enum.IsDefined(typeof(Under), w[k]) || line.StartsWith("Help") && k == 0) k++; string name = string.Join(" ", w, 0, k); Under u = (Under)Enum.Parse(typeof(Under), w[k]); string way = w.Length > k + 1 && w[k + 1] != "+" ? w[k + 1] : ""; bool hold = line.EndsWith("hold"); Glass g = u == Under.Zoom ? (Glass)Enum.Parse(typeof(Glass), w[w.Length - 1]) : Glass.None;
            Sim s = new Sim(4); s.C.Beak = true; for (int i = 0; i < Act.All.Length; i++) s.C.May[i] = false; s.Run(400, 0, 0); s.On = u; s.C.Way = way; s.C.Glass = g; s.Run(1300, 0, 0); if (hold) { s.Press(); s.Run(500, 0, 0); } while (s.L.Sprite.Contains("blink")) s.Step(0, 0); o.Add(Row(name, "sit", s.L));
            s.Run(640, 9, -3); o.Add(Row(name, "fly", s.L));
        }
        File.WriteAllLines(file, o.ToArray());
    }
    static void Folders()                                               // a copy in folders with awkward names: are his settings looked for beside him?
    {
        string top = Path.Combine(Path.GetTempPath(), "crow test " + Process.GetCurrentProcess().Id), wrong = ""; foreach (string name in new string[] { "his folder", "White%20Crow", "100%25 #1", "\u06A9\u0644\u0627\u063A" })
        {
            string dir = Path.Combine(top, name), exe = Path.Combine(dir, "CrowTest.exe"); Directory.CreateDirectory(dir); File.Copy(typeof(CrowTest).Assembly.Location, exe); File.WriteAllText(Path.Combine(dir, "here"), "");
            ProcessStartInfo i = new ProcessStartInfo(exe, "beside"); i.UseShellExecute = false; i.CreateNoWindow = true; using (Process p = Process.Start(i)) { p.WaitForExit(); if (p.ExitCode != 0) wrong += ", not in \"" + name + "\""; }
        }
        Directory.Delete(top, true); Check(wrong == "", "keeps his settings beside him, whatever the folder is called" + wrong);
    }
    static void Beside() { string file = (string)typeof(CrowApp).GetProperty("SettingsFile", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).GetValue(null, null); Check(File.Exists(Path.Combine(Path.GetDirectoryName(file), "here")), file); }
    static void MenuTest()
    {
        Folders();
        System.Reflection.BindingFlags f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance; string file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(CrowTest).Assembly.Location), "crow settings.txt"); if (File.Exists(file)) File.Delete(file);
        for (int round = 0; round < 2; round++)
        {
            CrowApp app = new CrowApp(new EventWaitHandle(false, EventResetMode.AutoReset)); NotifyIcon tray = (NotifyIcon)typeof(CrowApp).GetField("tray", f).GetValue(app); Menu.MenuItemCollection m = tray.ContextMenu.MenuItems; MenuItem idle = m[0], feet = m[1].MenuItems[0], beak = m[1].MenuItems[1];
            Func<Director> show = delegate { return (Director)typeof(CrowApp).GetField("show", f).GetValue(app); };
            MenuItem ex = m[2]; Func<string> now = delegate { Crow c = show().Crow; return (c.Beak ? "beak " : "feet ") + (c.Signs ? 1 : 0) + (c.Happy ? 1 : 0) + (c.Stretch ? 1 : 0) + (c.Tires ? 1 : 0) + (c.Feathers ? 1 : 0) + (show().Zooms ? 1 : 0) + (show().All ? 1 : 0); };
            if (round == 0)
            {
                Check(beak.Checked && now() == "beak 1111110", "starts with his beak and the extras on, unknown pointers left alone"); string ok = ""; for (int i = 0; i < 7; i++) { ex.MenuItems[i].PerformClick(); ok += now() + (ex.MenuItems[i].Checked ? "!" : "") + ","; ex.MenuItems[i].PerformClick(); }
                Check(ok == "beak 0111110,beak 1011110,beak 1101110,beak 1110110,beak 1111010,beak 1111100,beak 1111111!," && now() == "beak 1111110", "each extra can be switched off and on by itself"); feet.PerformClick(); ex.MenuItems[1].PerformClick(); ex.MenuItems[3].PerformClick(); idle.MenuItems[2 + 5].PerformClick(); idle.MenuItems[2 + 22].PerformClick(); Check(now() == "feet 1010110" && idle.MenuItems.Count == 23 + 5, "a choice: " + now() + " saved as " + File.ReadAllText(file).Replace("\r\n", " "));
            }
            else { Check(feet.Checked && now() == "feet 1010110" && !ex.MenuItems[1].Checked && ex.MenuItems[2].Checked && !idle.MenuItems[7].Checked && !show().Crow.May[5] && !show().Crow.May[22] && show().Crow.May[4], "still the same choice after a restart"); MenuItem pause = m[4]; idle.MenuItems[0].PerformClick(); Check(show().Crow.Due == 21, "the two switched off stay off, 21 left to show"); idle.MenuItems[27].PerformClick(); bool no = !show().Crow.May[0] && !show().Crow.May[9]; idle.MenuItems[26].PerformClick(); Check(no && show().Crow.May[5] && show().Crow.May[22], "idle actions: all off, all on"); pause.PerformClick(); pause.PerformClick(); Check(now() == "feet 1010110" && !pause.Checked, "and after " + pause.Text + " on and off"); ex.MenuItems[9].PerformClick(); bool none = now() == "feet 0000000"; ex.MenuItems[8].PerformClick(); beak.PerformClick(); Check(none && now() == "beak 1111110", "All off, All on, back to his beak"); }
            m[m.Count - 1].PerformClick(); tray.Dispose();
        }
        File.Delete(file);
        // asked to close from outside, as "taskkill" without /f does: a message to one of his windows
        CrowApp asked = new CrowApp(new EventWaitHandle(false, EventResetMode.AutoReset)); ((System.Windows.Forms.Timer)typeof(CrowApp).GetField("timer", f).GetValue(asked)).Stop(); Form window = (Form)typeof(Director).GetField("ghost", f).GetValue(typeof(CrowApp).GetField("show", f).GetValue(asked)); bool left = false, late = false; asked.ThreadExit += delegate { left = !late; };
        using (System.Windows.Forms.Timer enough = new System.Windows.Forms.Timer()) { enough.Interval = 3000; enough.Tick += delegate { late = true; asked.ExitThread(); }; enough.Start(); PostMessageW(window.Handle, 0x10, IntPtr.Zero, IntPtr.Zero); Application.Run(asked); }
        Check(left, "asked to close by Windows or another program: goes properly and puts the normal pointers back");
    }
    [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr w, uint m, IntPtr a, IntPtr b);
    static void Nudge() { Point c = Cursor.Position; Cursor.Position = new Point(c.X + 1, c.Y); Cursor.Position = c; }
    static void See(string dir)                                         // when is the pointer really on screen? Steps are marked by the window's corner colour.
    {
        if (!Resting(2500, 15000)) { Check(false, "mouse in use"); return; }
        Rectangle r; Patch p = Under_(out r); Point home = Cursor.Position; Process film = Film(dir, r); Label k = new Label(); k.Bounds = new Rectangle(0, 0, 16, 16); p.Controls.Add(k); Native.MagInitialize(); Stopwatch w = Stopwatch.StartNew(); bool moved = false;
        Color[] marks = { Color.Red, Color.Lime, Color.Blue, Color.Yellow, Color.Magenta, Color.Cyan }; int step = -1;
        while (w.ElapsedMilliseconds < 3000)
        {
            int at = (int)(w.ElapsedMilliseconds / 480); if (at != step && at < 6)
            {
                step = at; k.BackColor = marks[step]; k.Refresh();
                if (step == 1) Nudge(); if (step == 2) { Native.MagShowSystemCursor(false); Nudge(); } if (step == 3) Native.MagShowSystemCursor(true); if (step == 5) Nudge();
            }
            Point c = Cursor.Position; if (Math.Abs(c.X - home.X) > 1 || c.Y != home.Y) { moved = true; Forget(film, dir); break; } Application.DoEvents(); Thread.Sleep(3);
        }
        Native.MagShowSystemCursor(true); Native.MagUninitialize(); film.WaitForExit(3000); p.Dispose(); Console.WriteLine("  real mouse moved: " + moved);
    }
    static void Hang()                                                  // a second copy hides the pointer and freezes, to be killed: is the pointer back by itself?
    {
        Ghost g = new Ghost(); Point c = Cursor.Position; bool ok = g.Cover(art, new Look("sit", false, -art["sit"].BX, -art["sit"].BY), c.X + 40, c.Y + 60); Application.DoEvents(); Console.WriteLine(ok); Console.Out.Flush(); Thread.Sleep(15000);
    }
    static void Crash(string dir)
    {
        if (!Resting(2500, 15000)) { Check(false, "mouse in use"); return; }
        Rectangle r; Patch p = Under_(out r); Point home = Cursor.Position; bool moved = false; Label k = new Label(); k.Bounds = new Rectangle(0, 0, 16, 16); k.BackColor = Color.Lime; p.Controls.Add(k); Process film = Film(dir, r); Nudge();
        ProcessStartInfo i = new ProcessStartInfo(Application.ExecutablePath, "hang"); i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardOutput = true; Process child = null; Stopwatch w = Stopwatch.StartNew(); int step = 0;
        while (w.ElapsedMilliseconds < 3300)
        {
            if (step == 0 && w.ElapsedMilliseconds > 400) { step = 1; child = Process.Start(i); child.StandardOutput.ReadLine(); string said = child.StandardOutput.ReadLine(); Console.WriteLine("  hidden by the second copy: " + said); k.BackColor = Color.Blue; k.Refresh(); Nudge(); }
            if (step == 1 && w.ElapsedMilliseconds > 1700) { step = 2; child.Kill(); child.WaitForExit(); k.BackColor = Color.Yellow; k.Refresh(); Nudge(); }
            Point c = Cursor.Position; if (Math.Abs(c.X - home.X) > 1 || c.Y != home.Y) { moved = true; Forget(film, dir); break; } Application.DoEvents(); Thread.Sleep(3);
        }
        film.WaitForExit(3000); p.Dispose(); Console.WriteLine("  real mouse moved: " + moved);
    }
    static void Demo(string file, bool beak)                            // a little film: time x y text down pose right X Y carrying
    {
        List<string> o = new List<string>(); Sim s = new Sim(31); s.C.Beak = beak; s.X = 360; s.Y = 250; int n = 0;
        s.Seen = delegate(Sim q, Look l) { if (n++ % 2 == 0) o.Add(string.Join(" ", new object[] { q.T, (int)Math.Round(q.X), (int)Math.Round(q.Y), q.Text ? 1 : 0, q.Down ? 1 : 0, l.Sprite, l.Right ? 1 : 0, l.X, l.Y, q.C.Carrying ? 1 : 0 })); };
        Action<double, double, int> go = delegate(double x, double y, int ms) { double x0 = s.X, y0 = s.Y; int k = ms / 15; for (int i = 1; i <= k; i++) { double e = i / (double)k; e = e * e * (3 - 2 * e); s.Step(x0 + (x - x0) * e - s.X, y0 + (y - y0) * e - s.Y); } };
        s.Run(300, 0, 0); go(90, 215, 700); s.Run(250, 0, 0); s.Press(); s.Run(220, 0, 0); go(125, 215, 450); if (beak) go(185, 217, 1000);
        go(240, 90, 500); go(330, 80, 380); go(400, 170, 450); s.Run(550, 0, 0); s.Down = false; s.Run(700, 0, 0); go(300, 110, 450); s.Run(1500, 0, 0); File.WriteAllLines(file, o.ToArray());
    }
    [STAThread]
    static int Main(string[] a)
    {
        Native.SetProcessDPIAware(); Stopwatch w = Stopwatch.StartNew(); Console.WriteLine(a[0].ToUpper());
        art = new Sprites(a[0] == "demo" || a[0].StartsWith("show") ? 64 : a[0] == "live" || a[0] == "drag" ? Sprites.WantedPointer() : 32);
        if (a[0] == "turning") Turning(); if (a[0] == "store") Store(); if (a[0] == "showrest") ShowRest(a[1], int.Parse(a[2]), int.Parse(a[3])); if (a[0] == "walking") Walking(); if (a[0] == "wings") Wings(); if (a[0] == "clicking") Clicking(); if (a[0] == "carrying") Carrying(); if (a[0] == "ideas") Ideas(); if (a[0] == "zooming") Pointers(true); if (a[0] == "pointers") Pointers(false); if (a[0] == "acts") Acts(); if (a[0] == "signs") Signs(); if (a[0] == "showacts") ShowActs(a[1]); if (a[0] == "showpointers") ShowPointers(a[1]); if (a[0] == "applive") AppLive(a[1], a[2], a[3]); if (a[0] == "prints") Prints(a); if (a[0] == "known") KnownTest(a[1]); if (a[0] == "zoomlive") ZoomLive(a[1], a[2], a[3]); if (a[0] == "edges") Edges(a[1]); if (a[0] == "glasses") Glasses(a); if (a[0] == "show") Show(a[1]); if (a[0] == "labels") Labels(a[1], a[2]); if (a[0] == "plus") Plus(); if (a[0] == "drag") Drag(a[1], a.Length > 2); if (a[0] == "hang") Hang(); if (a[0] == "see") See(a[1]); if (a[0] == "crash") Crash(a[1]); if (a[0] == "menu") MenuTest(); if (a[0] == "beside") Beside(); if (a[0] == "text") Text(); if (a[0] == "idle") Idle(); if (a[0] == "live") Live(); if (a[0] == "demo") Demo(a[1], a.Length > 2);
        Console.WriteLine((bad == 0 ? "  PASS" : "  FAILED " + bad) + " in " + w.ElapsedMilliseconds + " ms"); return bad;
    }
}

// NJ-Sort: the author's animated signature in the window's footer, from nj-signature-kit (gif.mjs --clip, drawn in this window's colours at 2x).
// At rest the still signature; the pointer entering plays the write clip, a click plays the flourish clip, then the still returns.
// The clips are full-frame GIFs (no partial frames), so each frame decodes whole. Nothing plays when Windows animations or the Animate switch are off.
using System;
using System.Collections.Generic;
using System.Reflection;
using WC = System.Windows.Controls;
using WM = System.Windows.Media;
using WMI = System.Windows.Media.Imaging;
using WT = System.Windows.Threading;

class Signature {
    readonly WC.Image img;
    readonly WM.ImageSource still;
    readonly List<WM.ImageSource> writeFrames = new List<WM.ImageSource>(), flourishFrames = new List<WM.ImageSource>();
    readonly List<int> writeMs = new List<int>(), flourishMs = new List<int>();
    readonly WT.DispatcherTimer timer = new WT.DispatcherTimer();
    List<WM.ImageSource> frames; List<int> delays; int at;

    public Signature(WC.Image image) {
        img = image;
        var asm = Assembly.GetExecutingAssembly();
        var bi = new WMI.BitmapImage(); bi.BeginInit(); bi.StreamSource = asm.GetManifestResourceStream("sig-still.png"); bi.CacheOption = WMI.BitmapCacheOption.OnLoad; bi.EndInit(); bi.Freeze();
        still = bi; img.Source = still;
        Load(asm, "sig-write.gif", writeFrames, writeMs); Load(asm, "sig-flourish.gif", flourishFrames, flourishMs);
        timer.Tick += delegate { Step(); };
        img.MouseEnter += delegate { Play(writeFrames, writeMs, false); };
        img.MouseLeftButtonDown += delegate { Play(flourishFrames, flourishMs, true); };
    }

    static void Load(Assembly asm, string res, List<WM.ImageSource> frames, List<int> delays) {
        var dec = new WMI.GifBitmapDecoder(asm.GetManifestResourceStream(res), WMI.BitmapCreateOptions.PreservePixelFormat, WMI.BitmapCacheOption.OnLoad);
        foreach (var f in dec.Frames) {
            var md = f.Metadata as WMI.BitmapMetadata; object d = md == null ? null : md.GetQuery("/grctlext/Delay");
            int cs = d == null ? 4 : Convert.ToInt32(d);   // 1/100 s; 25 frames a second when the file does not say
            frames.Add(f); delays.Add(Math.Max(cs, 2) * 10);
        }
    }

    // a click may cut the write clip short; the pointer entering never cuts the flourish
    void Play(List<WM.ImageSource> clip, List<int> ms, bool interrupt) {
        if (!Theme.Motion || (Core.Cfg != null && !Core.Cfg.Animate) || clip.Count == 0) return;
        if (timer.IsEnabled && !interrupt) return;
        frames = clip; delays = ms; at = -1; Step();
    }

    void Step() {
        at++;
        if (at >= frames.Count) { timer.Stop(); img.Source = still; return; }
        img.Source = frames[at]; timer.Interval = TimeSpan.FromMilliseconds(delays[at]); timer.Start();
    }
}

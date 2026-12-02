// NJ-Sort: the update button in the window's footer, beside the version (the work itself is in Updater.cs).
// Press it to check GitHub for a newer release: it says "up to date", or turns into "Update to X"; pressing that downloads, verifies,
// swaps the exe and restarts. Results and errors appear as toasts, in plain words, and an error always leaves the running exe untouched.
using System;
using System.Threading;
using W = System.Windows;
using WC = System.Windows.Controls;

partial class MainWin {
    WC.Button updateBtn;
    static string busyText;   // what the button says while a check or an install runs (kept when the window is rebuilt for a language change)

    void WireUpdate() {
        updateBtn = N<WC.Button>("UpdateBtn");
        updateBtn.Click += delegate { OnUpdate(); };
        ShowUpdateState();
    }

    void ShowUpdateState() {
        var u = Updater.Latest; bool avail = u != null && u.Newer;
        updateBtn.IsEnabled = !Updater.Busy;
        updateBtn.Content = Updater.Busy ? busyText : avail ? Tx.F("btn.update_to", u.Tag) : Tx.T("btn.update");
        if (avail) { updateBtn.BorderBrush = Theme.Brush(Theme.Acc); updateBtn.FontWeight = W.FontWeights.Bold; }   // like the picked language button
        else { updateBtn.ClearValue(WC.Control.BorderBrushProperty); updateBtn.ClearValue(WC.Control.FontWeightProperty); }
    }

    void SetBusy(string text) { Updater.Busy = true; busyText = text; ShowUpdateState(); }

    void OnUpdate() {
        if (Updater.Busy) return;
        var u = Updater.Latest;
        var d = win.Dispatcher;
        if (u != null && u.Newer) {
            SetBusy(Tx.F("upd.downloading", u.Tag));
            new Thread(() => { string err = Updater.Apply(u); d.BeginInvoke(new Action(() => Installed(err))); }) { IsBackground = true }.Start();
        } else {
            SetBusy(Tx.T("upd.checking"));
            new Thread(() => { var i = Updater.Check(); d.BeginInvoke(new Action(() => Checked(i))); }) { IsBackground = true }.Start();
        }
    }

    void Checked(Updater.Info i) {
        Updater.Busy = false;
        if (i.Error != null) { Updater.Latest = null; Toast.Show("error", Tx.T("t.upd_chk.h"), Tx.T(i.Error)); Sfx.Play("error"); }
        else if (i.Newer) { Updater.Latest = i; Toast.Show("info", Tx.T("t.upd_new.h"), Tx.F("t.upd_new.b", i.Tag)); Sfx.Play("info"); }
        else { Updater.Latest = null; Toast.Show("info", Tx.T("t.upd_latest.h"), Tx.F("t.upd_latest.b", App.Version)); Sfx.Play("info"); }
        ShowUpdateState();
    }

    void Installed(string err) {
        if (err == null) { busyText = Tx.T("upd.restarting"); ShowUpdateState(); Core.Quit(); return; }   // the new exe starts itself once this one has quit
        Updater.Busy = false;
        Toast.Show("error", Tx.T("t.upd_err.h"), Tx.T(err)); Sfx.Play("error");
        ShowUpdateState();
    }
}

// NJ-Sort updates (Nader 2026-12-03, "like NJ-Flush"): reads the latest GitHub release, compares it with this version and, on request,
// downloads NJ-Sort.exe over HTTPS, checks its SHA-256 against the digest GitHub publishes for the asset, swaps it in and restarts.
// Every failure leaves the running exe untouched and comes back as a string-table key (Info.Error / Apply's result), never as raw exception text.
// NJSORT_RELEASE_URL replaces the release address, so the offline, bad-hash and rate-limit paths can be tried against a local stand-in.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;

static class Updater {
    public const string Repo = "NJ-Burrito/NJ-Sort", OldName = "NJ-Sort.old.exe";
    public class Info { public string Tag, Url, Sha, Error; public bool Newer; }
    public static Info Latest;   // set by a check that found a newer release; the window's button reads it
    public static bool Busy;

    static string ReleaseUrl {
        get { var e = Environment.GetEnvironmentVariable("NJSORT_RELEASE_URL"); return string.IsNullOrWhiteSpace(e) ? "https://api.github.com/repos/" + Repo + "/releases/latest" : e.Trim(); }
    }

    static HttpWebRequest Open(string url, int ms) {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;   // TLS 1.2 on .NET 4
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.UserAgent = "NJ-Sort/" + App.Version; req.Accept = "application/vnd.github+json"; req.Timeout = ms; req.ReadWriteTimeout = ms;
        return req;
    }

    // a failed request -> the key of the sentence that says why, in plain words
    static string WhyKey(Exception e) {
        var we = e as WebException; var r = we == null ? null : we.Response as HttpWebResponse;
        if (r != null && (r.StatusCode == HttpStatusCode.Forbidden || (int)r.StatusCode == 429)) return "upd.e.limit";   // GitHub's rate limit
        if (r != null) return "upd.e.read";
        return "upd.e.net";
    }

    public static Info Check() {
        try {
            string json;
            using (var r = new StreamReader(Open(ReleaseUrl, 10000).GetResponse().GetResponseStream())) json = r.ReadToEnd();
            return Parse(json, App.Version);
        } catch (Exception e) { App.Log("update check: " + e.Message); return new Info { Error = WhyKey(e) }; }
    }

    // a release reply -> tag, exe URL, its SHA-256 (the asset's "digest") and whether it is newer than `current`
    public static Info Parse(string json, string current) {
        var i = new Info();
        try {
            var tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
            var asset = Regex.Match(json, "\"name\"\\s*:\\s*\"NJ-Sort\\.exe\"[\\s\\S]*?\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"");
            if (!tag.Success) { i.Error = "upd.e.read"; return i; }
            if (!asset.Success) { i.Error = "upd.e.nofile"; return i; }
            i.Tag = tag.Groups[1].Value.TrimStart('v', 'V'); i.Url = asset.Groups[1].Value;
            var sha = Regex.Match(asset.Value, "\"digest\"\\s*:\\s*\"sha256:([0-9a-fA-F]{64})\"");
            if (sha.Success) i.Sha = sha.Groups[1].Value.ToLowerInvariant();
            i.Newer = new Version(i.Tag) > new Version(current);
        } catch (Exception e) { App.Log("update parse: " + e.Message); i.Error = "upd.e.read"; }
        return i;
    }

    // a real program file (starts with "MZ") whose SHA-256 is the one published
    public static bool ShaMatches(byte[] data, string sha) {
        if (data == null || sha == null || data.Length < 2 || data[0] != 'M' || data[1] != 'Z') return false;
        using (var h = System.Security.Cryptography.SHA256.Create()) return BitConverter.ToString(h.ComputeHash(data)).Replace("-", "").ToLowerInvariant() == sha.ToLowerInvariant();
    }

    // downloads, verifies, swaps and queues the restart. Returns null when the new exe is in place; otherwise the key of the reason it stopped.
    public static string Apply(Info i) {
        if (i == null || !i.Newer || i.Url == null) return "upd.e.read";
        if (i.Sha == null) return "upd.e.nosha";
        string tmp = App.HomeExe + ".new", old = Path.Combine(App.Dir, OldName);
        try {
            Directory.CreateDirectory(App.Dir);
            using (var resp = Open(i.Url, 30000).GetResponse())
            using (var src = resp.GetResponseStream())
            using (var dst = File.Create(tmp)) src.CopyTo(dst);
        } catch (Exception e) { App.Log("update download: " + e.Message); DeleteQuietly(tmp); return e is WebException ? WhyKey(e) : "upd.e.dl"; }
        try {
            if (!ShaMatches(File.ReadAllBytes(tmp), i.Sha)) { App.Log("update: checksum mismatch, nothing changed"); DeleteQuietly(tmp); return "upd.e.badsha"; }
            if (File.Exists(old)) File.Delete(old);
            File.Move(App.HomeExe, old);   // a running exe can be renamed, not overwritten
            try { File.Move(tmp, App.HomeExe); }
            catch (Exception e) { App.Log("update swap: " + e.Message); File.Move(old, App.HomeExe); DeleteQuietly(tmp); return "upd.e.write"; }
        } catch (Exception e) { App.Log("update install: " + e.Message); DeleteQuietly(tmp); return "upd.e.write"; }
        App.Log("updated " + App.Version + " -> " + i.Tag + ", restarting");
        // the new copy must wait until this process has quit and released the one-instance lock
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & start \"\" \"" + App.HomeExe + "\"") { CreateNoWindow = true, UseShellExecute = false });
        return null;
    }

    static void DeleteQuietly(string path) { try { File.Delete(path); } catch (IOException e) { App.Log("delete " + path + ": " + e.Message); } }

    // the previous exe is renamed aside by an update and removed by the next start
    public static void CleanOld() {
        string old = Path.Combine(App.Dir, OldName);
        if (File.Exists(old)) DeleteQuietly(old);
    }

    // --selftest: version compare, release parsing and the hash check, with no network
    public static System.Collections.Generic.List<string> SelfTest() {
        var bad = new System.Collections.Generic.List<string>();
        string sha = new string('a', 64);
        Func<string, string, string> rel = (tag, digest) => "{\"tag_name\":\"" + tag + "\",\"assets\":[{\"name\":\"NJ-Sort.exe\",\"digest\":" + (digest == null ? "null" : "\"sha256:" + digest + "\"") + ",\"browser_download_url\":\"https://example.test/NJ-Sort.exe\"}]}";
        Action<bool, string> ok = (c, what) => { if (!c) bad.Add("Updater: " + what); };
        var a = Parse(rel("v1.2.1", sha), "1.2.0"); ok(a.Error == null && a.Newer && a.Tag == "1.2.1" && a.Sha == sha && a.Url == "https://example.test/NJ-Sort.exe", "newer release read");
        ok(!Parse(rel("v1.2.1", sha), "1.2.1").Newer, "same version is not newer");
        ok(!Parse(rel("v1.2.0", sha), "1.2.1").Newer, "older release is not newer");
        ok(Parse(rel("v1.10.0", sha), "1.9.9").Newer, "1.10.0 is newer than 1.9.9 (numbers, not text)");
        ok(Parse(rel("v1.2.1", null), "1.2.0").Sha == null, "missing digest is kept missing");
        ok(Parse("{\"tag_name\":\"v9.0.0\",\"assets\":[]}", "1.0.0").Error == "upd.e.nofile", "release without the exe");
        ok(Parse("not json", "1.0.0").Error == "upd.e.read", "unreadable reply");
        ok(Parse(rel("v1.x", sha), "1.0.0").Error == "upd.e.read", "odd tag");
        byte[] exe = { (byte)'M', (byte)'Z', 1, 2, 3 }; string good;
        using (var h = System.Security.Cryptography.SHA256.Create()) good = BitConverter.ToString(h.ComputeHash(exe)).Replace("-", "").ToLowerInvariant();
        ok(ShaMatches(exe, good), "right hash accepted");
        ok(ShaMatches(exe, good.ToUpperInvariant()), "hash compare ignores case");
        ok(!ShaMatches(exe, sha), "wrong hash refused");
        ok(!ShaMatches(new byte[] { 1, 2, 3 }, null), "no hash refused");
        var junk = new byte[] { (byte)'<', (byte)'h', 1 }; string junkSha;
        using (var h = System.Security.Cryptography.SHA256.Create()) junkSha = BitConverter.ToString(h.ComputeHash(junk)).Replace("-", "").ToLowerInvariant();
        ok(!ShaMatches(junk, junkSha), "a file that is not a program is refused even with a matching hash");
        return bad;
    }
}

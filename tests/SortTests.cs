using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

static class SortTests {
    static int Main() {
        string home = Path.Combine(Path.GetTempPath(), "NJ-Sort-tests-" + Guid.NewGuid().ToString("N"));
        Environment.SetEnvironmentVariable("NJSORT_HOME", home);
        try {
            // App.Dir is initialized on first use; never access the user's data.
            Equal(home, App.Dir, "isolated home");
            RoundTrip();
            EmptySort();
            SortByName();
            Console.WriteLine("All sort tests passed.");
            return 0;
        } catch (Exception e) {
            Console.Error.WriteLine(e);
            return 1;
        } finally {
            if (Directory.Exists(home)) Directory.Delete(home, true);
        }
    }

    static void Equal<T>(T expected, T actual, string context) {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception(context + ": expected " + expected + ", got " + actual);
    }

    static void RoundTrip() {
        var saved = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var icons = new List<DIcon> {
            new DIcon { Name = "R\u00e4ksm\u00f6rg\u00e5s", N = 1, X = -120, Y = 40 },
            new DIcon { Name = "R\u00e4ksm\u00f6rg\u00e5s", N = 2, X = 0, Y = -80 },
            new DIcon { Name = "\u0645\u0644\u0641.txt", N = 1, X = 999, Y = 1 }
        };
        var original = Store.Add(icons, "Layout \u00e5", saved);
        Store.Reload();
        var loaded = Store.Find(original.Id);
        Equal(original.Id, loaded.Id, "id");
        Equal("Layout \u00e5", loaded.Name, "name");
        Equal(saved, loaded.Saved, "timestamp");
        Equal(saved.Kind, loaded.Saved.Kind, "timestamp kind");
        Equal(icons.Count, loaded.Icons.Count, "icon count");
        for (int i = 0; i < icons.Count; i++) {
            Equal(icons[i].Name, loaded.Icons[i].Name, "icon name");
            Equal(icons[i].N, loaded.Icons[i].N, "duplicate ordinal");
            Equal(icons[i].X, loaded.Icons[i].X, "x");
            Equal(icons[i].Y, loaded.Icons[i].Y, "y");
        }
    }

    static void EmptySort() {
        var sort = Store.Add(new List<DIcon>(), "", new DateTime(2026, 1, 3));
        Store.Reload();
        Equal(0, Store.Find(sort.Id).Icons.Count, "empty sort");
        Equal("", Store.Find(sort.Id).Name, "empty name");
    }

    static void SortByName() {
        var icons = new List<DIcon> {
            new DIcon { Name = "A.txt", N = 1 },
            new DIcon { Name = "Folder10", N = 1 },
            new DIcon { Name = "folder2", N = 2 },
            new DIcon { Name = "Recycle Bin", N = 1 },
            new DIcon { Name = "folder2", N = 1 },
            new DIcon { Name = "B.txt", N = 1 }
        };
        var kinds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) {
            { "A.txt", 2 }, { "B.txt", 2 }, { "Folder10", 1 }, { "Folder2", 1 }
        };
        var flow = Enumerable.Range(0, icons.Count).ToList();
        Planner.SortByName(flow, icons, kinds);
        Equal("3,4,2,1,0,5", string.Join(",", flow), "shell items, folders, files, natural names and duplicates");
        var subset = new List<int> { 5, 0 };
        Planner.SortByName(subset, icons, kinds);
        Equal("0,5", string.Join(",", subset), "only selected icons");
        var empty = new List<int>();
        Planner.SortByName(empty, icons, kinds);
        Equal(0, empty.Count, "empty flow");
    }
}

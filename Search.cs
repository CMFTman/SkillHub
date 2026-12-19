public record Hit(SkillFile File, string Snippet, int Rank);
public static class Search
{
    static bool Near(string a, string b)
    {
        if (a.Length < 4 || a.Length > 60 || Math.Abs(a.Length - b.Length) > 1) return false;
        if (a.Length > b.Length) return Near(b, a);
        int i = 0; while (i < a.Length && a[i] == b[i]) i++;
        if (i == a.Length) return true;
        if (a.Length < b.Length) return a[i..] == b[(i + 1)..];
        return a[(i + 1)..] == b[(i + 1)..] || (i + 1 < a.Length && a[i] == b[i + 1] && b[i] == a[i + 1] && a[(i + 2)..] == b[(i + 2)..]);
    }
    public static IEnumerable<Hit> Find(IEnumerable<SkillFile> files, State s, string query)
    {
        var terms = query.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List<Hit> hits = new();
        foreach (var f in files)
        {
            int score = 0; string snippet = f.Desc;
            foreach (string t in terms)
            {
                int i;
                if (f.Name.Equals(t, StringComparison.OrdinalIgnoreCase)) score += 100;
                else if (f.Name.Contains(t, StringComparison.OrdinalIgnoreCase)) score += f.Name.StartsWith(t, StringComparison.OrdinalIgnoreCase) ? 70 : 50;
                else if (f.Desc.Contains(t, StringComparison.OrdinalIgnoreCase)) score += 30;
                else if ((i = f.Body.IndexOf(t, StringComparison.OrdinalIgnoreCase)) >= 0) { score += 20; int start = Math.Max(0, i - 24); snippet = f.Body[start..Math.Min(f.Body.Length, start + 550)].TrimStart().Replace('\n', ' '); }
                else if (Regex.Split(f.Name.ToLowerInvariant(), @"[-_. ]").Any(x => Near(t, x))) score++;
                else { score = -1; break; }
            }
            if (score >= 0) hits.Add(new(f, snippet[..Math.Min(520, snippet.Length)], score));
        }
        return hits.OrderByDescending(x => x.Rank).ThenBy(x => x.File.Name);
    }
}


using System.IO.Enumeration;
using System.Security.Cryptography;
public record SkillFile(string Path, string Name, string Desc, string Body, string Version, string Source, string Id, string Hash, long Size, long Stamp, string Requires, bool Offline = false);
public class Snapshot
{
    public List<SkillFile> Files = new();
    public List<string> Errors = new();
    public int Parsed;
}
public static class Scanner
{
    public static string[] Defaults() => new[] { ".agents/skills", ".codex/skills", ".codex/plugins/cache", ".claude/skills", ".cursor/skills", ".gemini/skills" }.Select(s => Path.GetFullPath(s, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))).ToArray();
    public static bool Local(string path) => !string.IsNullOrEmpty(path) && path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && Path.IsPathFullyQualified(path) && !path.StartsWith(@"\\") && new DriveInfo(Path.GetPathRoot(path)).DriveType != DriveType.Network;
    public static bool Safe(string path)
    {
        try
        {
            if (!Local(path)) return false;
            string p = Path.GetPathRoot(path);
            foreach (var part in Path.GetFullPath(path)[p.Length..].Split('\\', StringSplitOptions.RemoveEmptyEntries))
            {
                p = Path.Combine(p, part); if (Link(p)) return false;
            }
            return true;
        }
        catch { return false; }
    }
    static readonly string dataDirectory = Library.DataDir;
    static readonly string dataPrefix = dataDirectory + Path.DirectorySeparatorChar;
    public static bool DataPath(string path) => path.Equals(dataDirectory, StringComparison.OrdinalIgnoreCase) || path.StartsWith(dataPrefix, StringComparison.OrdinalIgnoreCase);
    public static bool Link(string path) => File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint);
    public static Snapshot Scan(IEnumerable<string> roots, List<SkillFile> previous)
    {
        var result = new Snapshot();
        // Reuse a local buffer for this scan only. File contents never escape as spans.
        byte[] buffer = [];
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cache = previous.ToDictionary(x => x.Path, StringComparer.OrdinalIgnoreCase);
        foreach (var root in roots.OrderBy(x => x.Length))
        {
            var normalized = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)); var stack = new Stack<string>(); stack.Push(normalized);
            while (stack.TryPop(out var d))
            {
                try
                {

                    if (!seen.Add(d)) continue;
                    if (DataPath(d)) continue;
                    if (d.Equals(normalized, StringComparison.OrdinalIgnoreCase) && !Safe(d))
                    {
                        result.Errors.Add("目录不可用或包含链接 " + d);
                        var prefix = d + Path.DirectorySeparatorChar;
                        foreach (var oldFile in previous.Where(x => Path.GetFullPath(x.Path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))) result.Files.Add(oldFile with { Offline = true });
                        continue;
                    }
                    // Use one directory read. Materialize only directories and actual SKILL.md files.
                    if (Link(d)) { result.Errors.Add("已跳过链接 " + d); continue; }
                    var entries = new FileSystemEnumerable<(string path, FileAttributes attrs, long length, long stamp)>(
                        d, static (ref FileSystemEntry e) => (e.ToFullPath(), e.Attributes, e.Length, e.LastWriteTimeUtc.Ticks),
                        new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false })
                    {
                        ShouldIncludePredicate = static (ref FileSystemEntry e) => e.IsDirectory || e.FileName.Equals("SKILL.md", StringComparison.OrdinalIgnoreCase)
                    };
                    string p = null; long stamp = 0;
                    foreach (var entry in entries)
                    {
                        if ((entry.attrs & FileAttributes.ReparsePoint) != 0) { result.Errors.Add("已跳过链接 " + entry.path); continue; }
                        if ((entry.attrs & FileAttributes.Directory) != 0) { stack.Push(entry.path); continue; }
                        if (entry.length > 8 * 1024 * 1024) { result.Errors.Add("文件超过 8 MB " + entry.path); continue; }
                        p = entry.path; stamp = entry.stamp;
                    }
                    if (p == null || Link(p)) continue;
                    using var stream = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1);
                    var length = checked((int)stream.Length); if (length > 8 * 1024 * 1024) { result.Errors.Add("文件超过 8 MB " + p); continue; }
                    if (buffer.Length < length) buffer = new byte[length];
                    var bytes = buffer.AsSpan(0, length);
                    stream.ReadExactly(bytes);
                    string hash = Convert.ToHexString(SHA256.HashData(bytes));
                    if (cache.TryGetValue(p, out var old) && old.Hash == hash && old.Stamp == stamp) { result.Files.Add(old.Offline ? old with { Offline = false } : old); continue; }
                    result.Parsed++;
                    string body = Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF').Replace("\r\n", "\n");
                    var header = Regex.Match(body, @"\A---[ \t]*\n(.*?)^---[ \t]*(?:\n|$)", RegexOptions.Singleline | RegexOptions.Multiline);
                    var yaml = header.Groups[1].Value;
                    string Field(string key, string fallback = "")
                    {
                        var m = Regex.Match(yaml, @"(?m)^" + key + @":[ \t]*(.*)$");
                        var s = m.Groups[1].Value.Trim();
                        if (s is "|" or ">" or "|-" or ">-") s = string.Join(" ", yaml[(m.Index + m.Length)..].TrimStart('\n').Split('\n').TakeWhile(x => x.StartsWith(" ")).Select(x => x.Trim()));
                        return string.IsNullOrWhiteSpace(s) || s == "[" ? fallback : s.Trim('\'', '"');
                    }
                    string desc = Field("description");
                    if (desc.Length == 0) desc = body[header.Length..].Split('\n').Select(x => x.Trim().TrimStart('#').Trim()).FirstOrDefault(x => x.Length > 0) ?? "暂无简介";
                    var match = Regex.Match(d, @"(?i)^(.*\\plugins\\cache\\([^\\]+\\[^\\]+))\\([^\\]+)\\(skills\\.*)$");
                    string source = match.Success ? match.Groups[2].Value : Path.GetFileName(Path.GetDirectoryName(root)) + " / " + Path.GetFileName(root);
                    if (!match.Success && d.Contains(@"\scientific-agent-skills\", StringComparison.OrdinalIgnoreCase)) source = "scientific-agent-skills"; var id = match.Success ? match.Groups[1].Value + @"\" + match.Groups[4].Value : d;
                    result.Files.Add(new(p, Field("name", Path.GetFileName(d)), desc, body, Field(@"[ ]*version", match.Groups[3].Value), source, (match.Success ? "plugin:" : "dir:") + id.ToUpperInvariant(), hash, bytes.Length, stamp, Field("compatibility")));
                }
                catch (Exception e) { result.Errors.Add(d + " · " + e.Message); }
            }
        }
        result.Files = result.Files.OrderBy(x => x.Offline).DistinctBy(x => x.Path, StringComparer.OrdinalIgnoreCase).ToList(); return result;
    }
}
public sealed class Watch : IDisposable
{
    readonly List<FileSystemWatcher> all = new();
    readonly System.Threading.Timer timer;
    public Watch(IEnumerable<string> roots, Action refresh)
    {
        timer = new(_ => refresh(), null, -1, -1);
        void Changed() { try { timer.Change(750, -1); } catch (ObjectDisposedException) { } }
        foreach (var d in roots.Where(Scanner.Safe).Where(Directory.Exists)) try
            {
                if (!Scanner.Local(d) || Scanner.Link(d)) continue;
                var w = new FileSystemWatcher(d) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.DirectoryName | NotifyFilters.FileName | NotifyFilters.LastWrite };
                void Event(object sender, FileSystemEventArgs e)
                {
                    if (Scanner.DataPath(e.FullPath)) return;
                    if (e.ChangeType == WatcherChangeTypes.Created && !e.FullPath.EndsWith("SKILL.md", StringComparison.OrdinalIgnoreCase) && !Directory.Exists(e.FullPath)) return;
                    Changed();
                }
                w.Created += Event; w.Deleted += Event; w.Renamed += Event; w.Changed += (_, a) => { if (a.Name.EndsWith("SKILL.md", StringComparison.OrdinalIgnoreCase)) Changed(); }; w.Error += (_, _) => Changed();
                all.Add(w); w.EnableRaisingEvents = true;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
    }
    public void Dispose() { timer.Dispose(); foreach (var w in all) w.Dispose(); }
}





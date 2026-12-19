using System.Runtime.InteropServices;
using System.Text.Json;
public class Profile
{
    public string Note = "", Category = "", Tags = "", Sets = "";
    public bool Star, Hidden;
    public long Last;
}
public class State
{
    public List<string> Roots = Scanner.Defaults().Where(Directory.Exists).ToList(), History = new();
    public Dictionary<string, Profile> Profiles = new();
    public int View = 1; public int LayoutRevision;
    public bool First = true;
    public Profile For(string key) { if (!Profiles.TryGetValue(key, out var p)) Profiles[key] = p = new(); return p; }
}
public class Store
{
    const string Lib = "winsqlite3.dll";
    [DllImport(Lib, CharSet = CharSet.Unicode)] static extern int sqlite3_open16(string file, out IntPtr db);
    [DllImport(Lib)] static extern int sqlite3_close(IntPtr db);
    [DllImport(Lib)] static extern int sqlite3_exec(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, IntPtr callback, IntPtr arg, IntPtr err);
    [DllImport(Lib)] static extern int sqlite3_prepare_v2(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int n, out IntPtr stmt, IntPtr tail);
    [DllImport(Lib)] static extern int sqlite3_step(IntPtr stmt);
    [DllImport(Lib)] static extern IntPtr sqlite3_column_blob(IntPtr stmt, int col);
    [DllImport(Lib)] static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport(Lib)] static extern int sqlite3_bind_text(IntPtr stmt, int index, byte[] data, int length, IntPtr destructor);
    [DllImport(Lib)] static extern int sqlite3_column_bytes(IntPtr stmt, int col);
    [DllImport(Lib)] static extern int sqlite3_busy_timeout(IntPtr db, int milliseconds);
    [DllImport(Lib)] static extern int sqlite3_bind_blob(IntPtr stmt, int index, byte[] data, int length, IntPtr destructor);
    [DllImport(Lib)] static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);
    [DllImport(Lib)] static extern int sqlite3_column_type(IntPtr stmt, int col);
    readonly string path;
    static JsonSerializerOptions opts = new() { IncludeFields = true };
    public Store(string dir) { Directory.CreateDirectory(dir); path = Path.Combine(dir, "library.db"); }
    static void Require(bool ok) { if (!ok) throw new IOException("无法访问技能数据库，请检查磁盘空间及权限。"); }
    readonly object Gate = new();
    // Keep legacy SQLite TEXT rows readable; do not duplicate the index in SQL.
    byte[] Query(string sql, byte[] payload = null, bool binary = false)
    {
        lock (Gate)
        {
            var rc = sqlite3_open16(path, out var db);
            try
            {
                Require(rc == 0);
                Require(sqlite3_busy_timeout(db, 2500) == 0);
                Require(sqlite3_exec(db, "CREATE TABLE IF NOT EXISTS hub(k TEXT PRIMARY KEY,v TEXT)", 0, 0, 0) == 0);
                Require(sqlite3_prepare_v2(db, sql, -1, out var stmt, 0) == 0);
                try
                {
                    if (payload != null)
                    {
                        var bind = binary ? sqlite3_bind_blob(stmt, 1, payload, payload.Length, new IntPtr(-1)) : sqlite3_bind_text(stmt, 1, payload, payload.Length, new IntPtr(-1));
                        Require(bind == 0);
                        Require(sqlite3_step(stmt) == 101);
                        return null;
                    }
                    var step = sqlite3_step(stmt);
                    if (step == 101) return null;
                    Require(step == 100);
                    // sqlite3_open16 may store TEXT in UTF-16. Request UTF-8 explicitly for legacy rows.
                    var ptr = sqlite3_column_type(stmt, 0) == 4 ? sqlite3_column_blob(stmt, 0) : sqlite3_column_text(stmt, 0);
                    var bytes = new byte[sqlite3_column_bytes(stmt, 0)];
                    Marshal.Copy(ptr, bytes, 0, bytes.Length);
                    return bytes;
                }
                finally { sqlite3_finalize(stmt); }
            }
            finally { sqlite3_close(db); }
        }
    }
    T Get<T>(string key) where T : new()
    {
        var bytes = Query($"SELECT v FROM hub WHERE k='{key}'");
        return bytes == null ? new T() : JsonSerializer.Deserialize<T>(bytes, opts);
    }
    void Put<T>(string key, T value) => Query($"INSERT OR REPLACE INTO hub VALUES('{key}',?1)", JsonSerializer.SerializeToUtf8Bytes(value, opts));
    public State Load() => Upgrade(Get<State>("personal"));
    static State Upgrade(State s) { if (s.LayoutRevision == 0 || s.View != 0) s.View = 1; s.LayoutRevision = 1; return s; }
    public void Save(State s) => Put("personal", s);
    public List<SkillFile> Cache() => IndexCodec.Decode(Query("SELECT v FROM hub WHERE k='index'"));
    public void Index(List<SkillFile> files) => Query("INSERT OR REPLACE INTO hub VALUES('index',?1)", IndexCodec.Encode(files), true);
    public void Export(State s, string file) => File.WriteAllText(file, JsonSerializer.Serialize(new { Format = "SkillHub-1", Data = s }, opts));
    public State Read(string file)
    {
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            var root = doc.RootElement;
            static void Fields(JsonElement obj, params string[] keys)
            {
                var names = obj.EnumerateObject().Select(x => x.Name).ToList();
                if (names.Count != keys.Length || !keys.All(names.Contains)) throw new InvalidDataException();
            }
            Fields(root, "Format", "Data");
            if (root.GetProperty("Format").GetString() != "SkillHub-1") throw new InvalidDataException();
            var data = root.GetProperty("Data");
            if (data.TryGetProperty("LayoutRevision", out _)) Fields(data, "Roots", "History", "Profiles", "View", "First", "LayoutRevision"); else Fields(data, "Roots", "History", "Profiles", "View", "First");
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in data.GetProperty("Profiles").EnumerateObject())
            {
                if (!seen.Add(item.Name)) throw new InvalidDataException();
                Fields(item.Value, "Note", "Category", "Tags", "Sets", "Star", "Hidden", "Last");
            }
            var s = data.Deserialize<State>(opts);
            if (!data.TryGetProperty("Profiles", out _) || !data.TryGetProperty("Roots", out _) || s.View < 0 || s.View > 2 || s.Roots.Any(p => !Scanner.Local(p)) || s.History.Any(x => x == null) || s.Profiles.Values.Any(p => p?.Note == null || p.Category == null || p.Sets == null || p.Tags == null)) throw new InvalidDataException();
            return Upgrade(s);
        }
        catch (Exception e) { throw new InvalidDataException("备份无效，未更改数据。", e); }
    }
}







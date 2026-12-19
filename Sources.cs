using static StyleKit;

public sealed class SourceNode(string directory, string label)
{
    public string Directory { get; } = directory;
    public string Label { get; } = label;
    public int Count { get; private set; }
    public SkillFile Skill { get; private set; }
    public SortedDictionary<string, SourceNode> Children { get; } = new(StringComparer.OrdinalIgnoreCase);

    public static bool Contains(string folder, string file)
    {
        var prefix = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        if (!Path.EndsInDirectorySeparator(prefix)) prefix += Path.DirectorySeparatorChar;
        return Path.GetFullPath(file).StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    public static List<SourceNode> Build(IEnumerable<string> roots, IEnumerable<SkillFile> files)
    {
        var result = new List<SourceNode>();
        string[] labels = ["Agents · skills", "Codex · skills", "Codex · plugins", "Claude · skills", "Cursor · skills", "Gemini · skills"];
        var defaults = Scanner.Defaults();
        foreach (var path in roots.Select(r => Path.TrimEndingDirectorySeparator(Path.GetFullPath(r))).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x.Length))
        {
            if (result.Any(r => Contains(r.Directory, path))) continue;
            int index = Array.FindIndex(defaults, x => StringComparer.OrdinalIgnoreCase.Equals(path, x));
            var title = index >= 0 ? labels[index] : new DirectoryInfo(path).Name;
            result.Add(new(path, title));
        }
        foreach (var file in files)
        {
            var node = result.FirstOrDefault(r => Contains(r.Directory, file.Path));
            if (node == null) continue;
            node.Count++;
            var relative = Path.GetRelativePath(node.Directory, Path.GetDirectoryName(file.Path));
            if (relative != ".") foreach (var part in relative.Split(Path.DirectorySeparatorChar))
            {
                if (!node.Children.TryGetValue(part, out var child)) node.Children[part] = child = new(Path.Combine(node.Directory, part), part);
                node = child; node.Count++;
            }
            node.Skill = file;
        }
        return result;
    }
}

public partial class Library
{
    readonly HashSet<string> openFolders = new(StringComparer.OrdinalIgnoreCase);
    readonly StackPanel branches = new();
    string folder = "";
    bool initialTree = true;
    List<SourceNode> roots = new();
    SourceNode FindFolder(string path)
    {
        if (path == null) return null;
        foreach (var root in roots)
        {
            if (StringComparer.OrdinalIgnoreCase.Equals(path, root.Directory)) return root;
            if (!SourceNode.Contains(root.Directory, path)) continue;
            var node = root;
            foreach (var name in Path.GetRelativePath(root.Directory, path).Split(Path.DirectorySeparatorChar))
            {
                if (!node.Children.TryGetValue(name, out node)) return null;
            }
            return node;
        }
        return null;
    }
    // Skip a directory only if its sole child is itself a container.
    static bool Skip(SourceNode n) => n != null && n.Skill == null && n.Children.Count == 1 && n.Children.Values.First().Children.Count != 0;
    SourceNode ParentLevel()
    {
        var up = FindFolder(Path.GetDirectoryName(folder));
        while (Skip(up)) up = FindFolder(Path.GetDirectoryName(up.Directory));
        return up;
    }
    void Navigate(SourceNode node)
    {
        Reset(); delay.Stop(); tab = 0;
        if (node != null)
        {
            while (Skip(node))
            {
                openFolders.Add(node.Directory);
                node = node.Children.Values.First();
            }
            folder = node.Directory; kind = "folder"; scope = node.Label;
            if (node.Children.Count > 0) openFolders.Add(folder);
            Current = node.Skill;
        }
        Layout(); BuildNav(); Draw(); listing.ScrollToTop();
        if (node?.Skill != null && node.Children.Count == 0) Select(node.Skill);
        else { Details(); reader.ScrollToTop(); }
    }
    HashSet<string> ShowLevel()
    {
        if (folder == "") return null;
        var node = FindFolder(folder);
        var up = ParentLevel();
        items.Children.Add(Btn(Row(T("↑   ", 17, true), T(up == null ? "全部技能" : "上一级", 14, false, Muted)), () => Navigate(up), up?.Directory ?? "全部技能"));
        var visible = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (node == null) return visible;
        if (node.Skill != null) visible.Add(node.Skill.Path);
        foreach (var child in node.Children.Values)
        {
            if (child.Children.Count == 0 && child.Skill != null) { visible.Add(child.Skill.Path); continue; }
            if (stars && !scan.Files.Any(f => SourceNode.Contains(child.Directory, f.Path) && state.For(f.Id).Star)) continue;
            var line = new DockPanel();
            line.Children.Add(Icon("folder", 27));
            var name = T(child.Label, 16, true); name.Margin = new(11, 0, 4, 0);
            line.Children.Add(Bar(name, T("›", 23, false, Muted)));
            var row = Btn(line, () => Navigate(child), child.Directory); row.Tag = child; row.MinHeight = 56;
            items.Children.Add(row); items.Children.Add(Rule());
        }
        return visible;
    }
    readonly Dictionary<string, (bool open, bool active, DockPanel row)> treeRows = new(StringComparer.OrdinalIgnoreCase);
    void Sources()
    {
        if (branches.Parent == null)
        {
            var title = Bar(T("安装来源", 15, true), Btn(T("全部折叠", 12, false, Muted), () => { openFolders.Clear(); BuildNav(); }));
            nav.Children.Add(Box(title, null, 4)); nav.Children.Add(branches);
        }
        int cursor = 0;
        void Place(DockPanel control)
        {
            if (cursor >= branches.Children.Count) branches.Children.Add(control);
            else if (branches.Children[cursor] != control)
            {
                if (control.Parent == branches) branches.Children.RemoveRange(cursor, branches.Children.IndexOf(control) - cursor);
                else branches.Children.Insert(cursor, control);
            }
            cursor++;
        }
        if (initialTree && roots.Any(x => x.Count > 0))
        {
            foreach (var r in roots.Where(x => x.Children.Count is > 0 and <= 8)) openFolders.Add(r.Directory);
            initialTree = false;
        }

        var pending = new Stack<(SourceNode node, int depth)>();
        foreach (var root in roots.AsEnumerable().Reverse()) pending.Push((root, 0));
        while (pending.TryPop(out var entry))
        {
            var node = entry.node; var depth = entry.depth;
            var path = node.Directory; var open = openFolders.Contains(path);
            var hasChildren = node.Children.Count > 0;
            bool active = StringComparer.OrdinalIgnoreCase.Equals(folder, path) || (hasChildren && !open && folder != "" && SourceNode.Contains(path, folder));
            if (open) foreach (var child in node.Children.Values.Reverse()) pending.Push((child, depth + 1));
            if (treeRows.TryGetValue(path, out var cached) && cached.open == open && cached.active == active)
            {
                Place(cached.row); continue;
            }
            var row = new DockPanel { Margin = new(Math.Min(82, depth * 12), 0, 0, 0) };
            if (hasChildren)
            {
                var arrow = Btn(T(open ? "▾" : "▸", 16), () =>
                {
                    if (!openFolders.Remove(path)) openFolders.Add(path);
                    BuildNav();
                }, open ? "折叠" : "展开");
                arrow.Padding = new(4, 5, 4, 5); arrow.Width = 22; arrow.Tag = path; row.Children.Add(arrow);
            }
            else row.Children.Add(new Border { Width = 26 });
            var text = T(node.Label, 14, depth == 0 || active);
            text.TextWrapping = TextWrapping.NoWrap; text.TextTrimming = TextTrimming.CharacterEllipsis; text.Margin = new(7, 0, 3, 0);
            var body = new DockPanel();
            body.Children.Add(Icon(hasChildren || node.Skill == null ? "folder" : "document", 16));
            body.Children.Add(Bar(text, hasChildren || node.Skill == null ? T(node.Count.ToString(), 12, false, Muted) : null));
            var link = Btn(body, () => Navigate(node), path, active);
            link.Padding = new(3, 7, 4, 7); link.Tag = node;
            row.Children.Add(link); treeRows[path] = (open, active, row); Place(row);
        }
        if (branches.Children.Count > cursor) branches.Children.RemoveRange(cursor, branches.Children.Count - cursor);
    }
}



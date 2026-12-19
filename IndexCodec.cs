using System.Text.Json;

// Only the disposable catalogue uses this format. User data and backups remain JSON.
public static class IndexCodec
{
    const int Magic = 0x31494853; // SHI1
    static readonly UTF8Encoding Utf8 = new(false, true);
    public static byte[] Encode(List<SkillFile> files)
    {
        int size = 8;
        foreach (var f in files) size = checked(size + Utf8.GetByteCount(f.Body) + 1024);
        using var stream = new MemoryStream(size);
        using var writer = new BinaryWriter(stream, Utf8, true);
        writer.Write(Magic); writer.Write(files.Count);
        foreach (var f in files)
        {
            writer.Write(f.Path); writer.Write(f.Name); writer.Write(f.Desc);
            writer.Write(f.Body); writer.Write(f.Version); writer.Write(f.Source);
            writer.Write(f.Id); writer.Write(f.Hash); writer.Write(f.Size);
            writer.Write(f.Stamp); writer.Write(f.Requires); writer.Write(f.Offline);
        }
        return stream.ToArray();
    }
    public static List<SkillFile> Decode(byte[] bytes)
    {
        if (bytes == null || bytes.Length == 0) return [];
        try
        {
            if (bytes[0] == '[') return JsonSerializer.Deserialize<List<SkillFile>>(bytes) ?? [];
            using var stream = new MemoryStream(bytes, false);
            using var r = new BinaryReader(stream, Utf8);
            if (r.ReadInt32() != Magic) return [];
            int count = r.ReadInt32();
            if (count < 0 || count > bytes.Length / 26) return [];
            string Text()
            {
                int n = r.Read7BitEncodedInt();
                if (n < 0 || n > stream.Length - stream.Position) throw new EndOfStreamException();
                var text = Utf8.GetString(bytes, (int)stream.Position, n);
                stream.Position += n;
                return text;
            }
            var result = new List<SkillFile>(count);
            for (int i = 0; i < count; i++)
                result.Add(new(Text(), Text(), Text(), Text(), Text(), Text(), Text(), Text(),
                    r.ReadInt64(), r.ReadInt64(), Text(), r.ReadBoolean()));
            return stream.Position == stream.Length ? result : [];
        }
        catch (Exception e) when (e is IOException or FormatException or DecoderFallbackException or JsonException) { return []; }
    }
}

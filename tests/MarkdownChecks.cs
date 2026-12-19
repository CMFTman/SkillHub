using System.Windows.Documents;
using System.Windows;
using System.Linq;
using System;
static class MarkdownChecks
{
    public static void Audit(Snapshot scan)
    {
        int failures = 0;
        void OnError(object sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs a)
        {
            var trace = a.Exception.StackTrace ?? "";
            if (trace.Contains("NativeMarkdown") && (trace.Contains("ConvertBlock") || trace.Contains("Markdig.Markdown.Parse")))
            {
                failures++;
                if (failures < 3) Console.WriteLine(a.Exception.Message);
            }
        }
        AppDomain.CurrentDomain.FirstChanceException += OnError;
        try { foreach (var f in scan.Files) Reader.Render(f.Body); }
        finally { AppDomain.CurrentDomain.FirstChanceException -= OnError; }
        Console.WriteLine($"Rendered {scan.Files.Count}, observed parser/renderer exceptions {failures}");
    }
    public static void Run()
    {
        var input = """
---
name: sample
---
# Guide

3. **Outer**
   - *item*
   - [x] done

> paragraph ~~old~~

| A | B |
| :--- | ---: |
| X\|Y | z |

~~~cs
var a = 1;
~~~

![alt](https://invalid.example/a.png) [unsafe](javascript:test) [external](https://example.org)
""";
        var doc = Reader.Render(input);
        var text = new TextRange(doc.ContentStart, doc.ContentEnd).Text;
        var list = doc.Blocks.OfType<System.Windows.Documents.List>().SingleOrDefault();
        if (list == null || list.StartIndex != 3 || !list.ListItems.FirstListItem.Blocks.OfType<System.Windows.Documents.List>().Any()) throw new Exception("nested numbering");
        if (text.Contains("name: sample") || !text.Contains("done") || !text.Contains("X|Y") || !text.Contains("var a = 1;")) throw new Exception("content loss: " + text);
        var table = doc.Blocks.OfType<Table>().Single();
        if (table.RowGroups[0].Rows[1].Cells.Count != 2 || table.RowGroups[0].Rows[1].Cells[1].TextAlignment != TextAlignment.Right) throw new Exception("table");
        var p = (Paragraph)doc.Blocks.LastBlock;
        if (p.Inlines.OfType<Hyperlink>().Count() != 1 || p.Inlines.OfType<InlineUIContainer>().Any()) throw new Exception("unsafe link");
        if (!doc.Blocks.OfType<Section>().Any()) throw new Exception("quote");
        if (!text.Contains("☑")) throw new Exception("task marker");
        var box = new System.Windows.Controls.RichTextBox(doc) { Width = 660, Padding = new Thickness(22), Background = StyleKit.Paper, BorderThickness = new Thickness(0), IsReadOnly = true };
        box.Measure(new Size(660, double.PositiveInfinity)); box.Arrange(new Rect(0, 0, 660, box.DesiredSize.Height)); box.UpdateLayout();
        var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(660, (int)Math.Ceiling(box.ActualHeight), 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(box);
        var png = new System.Windows.Media.Imaging.PngBitmapEncoder(); png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using (var f = System.IO.File.Create("../markdown.png")) png.Save(f);
        Console.WriteLine("PASS markdown lists, front matter, quotes, tasks, table escapes and alignment, fences, links");
    }
}

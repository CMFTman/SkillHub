using Markdig;
using M=Markdig.Syntax;
using I=Markdig.Syntax.Inlines;
using MT=Markdig.Extensions.Tables;
using System.Windows.Documents;
using System.Diagnostics;
using static StyleKit;

internal static class NativeMarkdown {
 static readonly MarkdownPipeline Pipeline=new MarkdownPipelineBuilder().UseYamlFrontMatter().UsePipeTables()
   .UseTaskLists().UseEmphasisExtras().UseAutoLinks().DisableHtml().Build();
 static readonly FontFamily Mono=new("Consolas, Microsoft YaHei UI");

 public static IEnumerable<Block> Parse(string source){
    M.MarkdownDocument doc;
    try{doc=Markdown.Parse(source,Pipeline);}
    catch(Exception ex) when(ex is not OutOfMemoryException){doc=null;}
    if(doc==null){yield return new Paragraph(new Run(source));yield break;}
    foreach(var node in doc){
        if(node is Markdig.Extensions.Yaml.YamlFrontMatterBlock)continue;
        Block block;
        try{block=ConvertBlock(node,0);}
        catch(Exception ex) when(ex is not OutOfMemoryException){
            block=new Paragraph(new Run(node.Span.Start>=0&&node.Span.End<source.Length&&node.Span.End>=node.Span.Start?source[node.Span.Start..(node.Span.End+1)]:source));
        }
        yield return block;
    }
 }
 static void Children(M.ContainerBlock parent,BlockCollection result,int depth){
    foreach(var child in parent)result.Add(ConvertBlock(child,depth+1));
    if(result.Count==0)result.Add(new Paragraph());
 }
 static Block ConvertBlock(M.Block block,int depth){
    if(depth>40)throw new FormatException();
    if(block is M.CodeBlock code){
        var body=new Paragraph(new Run(code.Lines.ToString())){FontFamily=Mono,FontSize=14,LineHeight=21,Margin=new(0),Padding=new(11,8,11,10),Background=Soft};
        if(code is not M.FencedCodeBlock fence||string.IsNullOrWhiteSpace(fence.Info))return body;
        var section=new Section{Margin=new(0,6,0,10)};
        section.Blocks.Add(new Paragraph(new Run(fence.Info)){Background=Line,Foreground=Muted,FontFamily=Mono,FontSize=13,Padding=new(11,4,11,4),Margin=new(0)});
        section.Blocks.Add(body);return section;
    }
    if(block is M.ListBlock list){
        var result=new System.Windows.Documents.List{MarkerStyle=list.IsOrdered?TextMarkerStyle.Decimal:depth==0?TextMarkerStyle.Disc:TextMarkerStyle.Circle,Margin=new(0,3,0,5),Padding=new(26,0,0,0)};
        if(list.IsOrdered&&int.TryParse(list.OrderedStart,out int start)&&start>0)result.StartIndex=start;
        foreach(var item in list.OfType<M.ListItemBlock>()){
            var li=new ListItem();Children(item,li.Blocks,depth);result.ListItems.Add(li);
        }
        return result;
    }
    if(block is MT.Table table){
        var view=new Table{CellSpacing=1,FontSize=14,Margin=new(0,8,0,12)};
        var rows=new TableRowGroup();view.RowGroups.Add(rows);
        foreach(var row in table.OfType<MT.TableRow>()){
            var r=new TableRow{Background=row.IsHeader?Line:rows.Rows.Count%2==0?Side:Paper,FontWeight=row.IsHeader?FontWeights.Bold:FontWeights.Normal};
            rows.Rows.Add(r);
            int index=0;
            foreach(var cell in row.OfType<MT.TableCell>()){
                var c=new TableCell{Padding=new(7,5,7,5),BorderThickness=new(.5),BorderBrush=Line};
                if(index<table.ColumnDefinitions.Count)c.TextAlignment=table.ColumnDefinitions[index].Alignment switch {
                    MT.TableColumnAlign.Center=>TextAlignment.Center, MT.TableColumnAlign.Right=>TextAlignment.Right,_=>TextAlignment.Left};
                Children(cell,c.Blocks,depth);
                r.Cells.Add(c);index++;
            }
        }
        return view;
    }
    if(block is M.QuoteBlock quote){
        var q=new Section{Background=Side,BorderBrush=Muted,BorderThickness=new(3,0,0,0),Margin=new(0,8,0,10),Padding=new(12,6,8,6)};
        Children(quote,q.Blocks,depth);return q;
    }
    if(block is M.ThematicBreakBlock)return new Paragraph{BorderThickness=new(0,1,0,0),BorderBrush=Line,FontSize=1,LineHeight=1,Margin=new(0,10,0,8)};
    var p=new Paragraph{Margin=depth>0?new Thickness(0,1,0,2):new Thickness(0,5,0,9),LineHeight=depth>0?22:25};
    if(block is M.HeadingBlock h){
        p.FontSize=h.Level switch{1=>29,2=>25,3=>21,_=>18};p.FontWeight=FontWeights.Bold;p.LineHeight=double.NaN;
        p.Margin=new(0,16,0,8);
    }
    if(block is M.LeafBlock leaf){
        if(leaf.Inline!=null)Append(leaf.Inline,p.Inlines,0);else p.Inlines.Add(new Run(leaf.Lines.ToString()));
    }
    return p;
 }
 static Span Link(string url){
    if(!Uri.TryCreate(url,UriKind.Absolute,out var uri)||uri.Scheme is not ("https" or "http"))return new Span{ToolTip=url};
    var link=new Hyperlink{Foreground=Ink,ToolTip=uri.AbsoluteUri};
    link.Click+=(_,_)=>{if(MessageBox.Show("使用浏览器打开？\n"+uri.AbsoluteUri,"外部链接",MessageBoxButton.YesNo)==MessageBoxResult.Yes)Process.Start(new ProcessStartInfo(uri.AbsoluteUri){UseShellExecute=true});};
    return link;
 }
 static void Append(I.ContainerInline node,InlineCollection target,int depth){
    if(depth>40)throw new FormatException();
    foreach(var part in node){
        switch(part){
            case I.LiteralInline text:target.Add(new Run(text.Content.ToString()));break;
            case I.CodeInline inline:target.Add(new Run(inline.Content){FontFamily=Mono,FontSize=14,Background=Soft});break;
            case I.LineBreakInline br:if(br.IsHard)target.Add(new LineBreak());else target.Add(new Run(" "));break;
            case I.HtmlEntityInline entity:target.Add(new Run(entity.Transcoded.ToString()));break;
            case Markdig.Extensions.TaskLists.TaskList task:target.Add(new Run(task.Checked?"☑ ":"☐ "){FontFamily=new FontFamily("Segoe UI Symbol")});break;
            case I.AutolinkInline auto:var a=Link(auto.Url);a.Inlines.Add(new Run(auto.Url));target.Add(a);break;
            case I.LinkInline link:
                var span=link.IsImage?new Span{Foreground=Muted,ToolTip=link.Url}:Link(link.Url);
                if(link.IsImage)span.Inlines.Add(new Run("图片 · "));
                Append(link,span.Inlines,depth+1);target.Add(span);break;
            case I.EmphasisInline em:
                Span emphasis=em.DelimiterChar switch{
                    '~'=>new Span{TextDecorations=TextDecorations.Strikethrough},
                    '+'=>new Underline(), '='=>new Span{Background=Soft},
                    _=>em.DelimiterCount>=2?new Bold():new Italic()};
                Append(em,emphasis.Inlines,depth+1);target.Add(emphasis);break;
            case I.ContainerInline nested:Append(nested,target,depth+1);break;
            default:target.Add(new Run(part.ToString()));break;
        }
    }
 }
}

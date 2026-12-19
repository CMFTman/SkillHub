$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
$images=@{}
$sizes=16,20,24,32,40,48,64,96,128,256
foreach($n in $sizes){
 $v=[Windows.Media.DrawingVisual]::new()
 $c=$v.RenderOpen()
 $c.PushTransform([Windows.Media.ScaleTransform]::new($n/256,$n/256))
 $ink=[Windows.Media.BrushConverter]::new().ConvertFromString('#24211E')
 $ivory=[Windows.Media.BrushConverter]::new().ConvertFromString('#FFFAED')
 $c.DrawRoundedRectangle($ink,$null,[Windows.Rect]::new(4,4,248,248),55,55)
 $pen=[Windows.Media.Pen]::new($ivory,12)
 $pen.LineJoin='Round';$pen.StartLineCap='Round';$pen.EndLineCap='Round'
 $c.DrawGeometry($null,$pen,[Windows.Media.Geometry]::Parse('M40,163 L128,209 216,163 M40,128 L128,174 216,128'))
 $c.DrawGeometry($ivory,$null,[Windows.Media.Geometry]::Parse('M36,92 Q31,89 37,85 L124,41 Q128,39 132,41 L219,85 Q225,89 220,92 L131,138 Q128,140 125,138 Z'))
 $c.DrawGeometry($ink,$null,[Windows.Media.Geometry]::Parse('M89,75 L112,63 178,96 178,128 164,122 152,138 152,107 Z'))
 $c.DrawGeometry($ivory,$null,[Windows.Media.Geometry]::Parse('M158,103 L172,96 172,126 165,124 158,133 Z'))
 $c.Pop();$c.Close()
 $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new($n,$n,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $bmp.Render($v)
 $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
 $ms=[IO.MemoryStream]::new();$png.Save($ms);$images[$n]=$ms.ToArray();$ms.Dispose()
}
$w=[IO.BinaryWriter]::new([IO.File]::Create("$PSScriptRoot\..\SkillHub.ico"))
$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]$sizes.Count)
$addr=6+16*$sizes.Count
foreach($n in $sizes){
 $w.Write([byte]($n%256));$w.Write([byte]($n%256));$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]32)
 $w.Write([int]$images[$n].Length);$w.Write([int]$addr);$addr+=$images[$n].Length
}
foreach($n in $sizes){$w.Write([byte[]]$images[$n])}
$w.Close()
[IO.File]::WriteAllBytes("$PSScriptRoot\..\SkillHub.png",$images[256])

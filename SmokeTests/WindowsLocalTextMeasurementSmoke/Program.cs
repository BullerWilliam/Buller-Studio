using BullerStudio.Services;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var request=new LocalTextMeasureRequest("iiiiiiii",20,"Segoe UI",400,false,0,0);
        var narrow=GuiRenderService.MeasureLocalText(request,1);
        var wide=GuiRenderService.MeasureLocalText(request with {Text="WWWWWWWW"},1);
        var larger=GuiRenderService.MeasureLocalText(request with {Size=40},1);
        var paragraph=request with {Text="hello world hello world hello world"};
        var unwrapped=GuiRenderService.MeasureLocalText(paragraph,1);
        var wrapped=GuiRenderService.MeasureLocalText(paragraph with {Width=60},1);
        if(narrow.Width<=0 || narrow.Height<=0 || wide.Width<=narrow.Width || larger.Width<=narrow.Width
            || larger.Height<=narrow.Height || wrapped.Height<=unwrapped.Height || wrapped.Width>61)
            throw new Exception($"Unexpected WPF text metrics: {narrow}, {wide}, {larger}, {unwrapped}, {wrapped}");
        var bold=GuiRenderService.MeasureLocalText(request with {Text="WWWW",Weight=700},1);
        var styled=GuiRenderService.MeasureLocalText(request with {Text="<b>WWWW</b>",RichText=true},1);
        var literal=GuiRenderService.MeasureLocalText(request with {Text="<b>WWWW</b>"},1);
        var italic=GuiRenderService.MeasureLocalText(request with {Text="Hello",Italic=true},1);
        var styledItalic=GuiRenderService.MeasureLocalText(request with {Text="<i>Hello</i>",RichText=true},1);
        var color=GuiRenderService.MeasureLocalText(request with {Text="<font color='#FF0000'>Hello</font>",RichText=true},1);
        var plain=GuiRenderService.MeasureLocalText(request with {Text="Hello"},1);
        var multi=GuiRenderService.MeasureLocalText(request with {Text="<b>Hello</b><br/>&lt;x&gt;",RichText=true},1);
        var malformed=GuiRenderService.MeasureLocalText(request with {Text="<b>broken",RichText=true},1);
        var malformedLiteral=GuiRenderService.MeasureLocalText(request with {Text="<b>broken"},1);
        var empty=GuiRenderService.MeasureLocalText(request with {Text="<!-- hidden -->",RichText=true},1);
        bool Same((double Width,double Height) a,(double Width,double Height) b)=>Math.Abs(a.Width-b.Width)<.01&&Math.Abs(a.Height-b.Height)<.01;
        if(!Same(bold,styled)||!Same(italic,styledItalic)||!Same(color,plain)||!Same(malformed,malformedLiteral)
            ||literal.Width<=styled.Width||multi.Height<=plain.Height||empty!=(0d,0d))
            throw new Exception("RichText actual formatted measurement mismatch.");
        var sized=GuiRenderService.MeasureLocalText(request with {Text="<font size='40' weight='900' color='#FF0000'>WWWW</font>",RichText=true},1);
        var expectedSizeWeight=GuiRenderService.MeasureLocalText(request with {Text="WWWW",Size=40,Weight=900},1);
        var nested=GuiRenderService.MeasureLocalText(request with {Text="<b><font weight='Regular'>Hello</font></b>",RichText=true},1);
        if(!Same(sized,expectedSizeWeight)||!Same(nested,plain)||sized.Height<=plain.Height)throw new Exception("RichText size/weight native measurement mismatch.");
        Console.WriteLine("WINDOWS_LOCAL_RICH_TEXT_MEASUREMENT_OK");
        Console.WriteLine("WINDOWS_LOCAL_TEXT_MEASUREMENT_OK");
    }
}

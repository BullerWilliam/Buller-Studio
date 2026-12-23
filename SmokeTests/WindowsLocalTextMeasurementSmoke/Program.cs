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
        Console.WriteLine("WINDOWS_LOCAL_TEXT_MEASUREMENT_OK");
    }
}

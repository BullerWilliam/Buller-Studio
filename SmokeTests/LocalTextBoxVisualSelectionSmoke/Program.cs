using BullerStudio.Services;
using System.Windows.Controls;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var input=new TextBox {Text="A👋éZ"};
        input.Select(1,2);
        var range=GuiRenderService.ReadLocalTextBoxSelection(input);
        if(range.Text!=input.Text || range.Start!=1 || range.Length!=2 || range.Focused)
            throw new Exception("WPF selection range was not read correctly.");
        if(LocalTextBoxBytePositions.ToBytePosition(range.Text,range.Start)!=2
            || LocalTextBoxBytePositions.ToBytePosition(range.Text,range.Start+range.Length)!=6
            || LocalTextBoxBytePositions.TryToUtf16(range.Text,3,out _))
            throw new Exception("WPF UTF-16 to Luau UTF-8 selection conversion failed.");
        GuiRenderService.ApplyLocalTextBoxSelection(input,0,0);
        if(input.SelectionStart!=1 || input.SelectionLength!=2)
            throw new Exception("Unfocused native input was changed.");
        Console.WriteLine("LOCAL_TEXTBOX_VISUAL_SELECTION_OK");
    }
}

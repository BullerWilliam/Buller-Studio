using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var box=new SceneNode {Type="TextBox",Name="Box",Text="",PlaceholderText="Hint",TextColor="#00FF00",PlaceholderColor3="#AA2255",TextTransparency=.5f,TextSize=23,Size=[160,80,0],BorderSizePixel=0};
        scene.Gui.Children[0].Children.Add(box);
        var viewport=GuiRenderService.Render(scene,true,320,240,textChanged:(node,text)=>node.Text=text);
        viewport.Measure(new Size(320,240));
        viewport.Arrange(new Rect(0,0,320,240));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        TextBlock? hint=null;
        TextBox? input=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is TextBlock block && block.Text=="Hint")hint=block;
            if(visual is TextBox native && native.Tag==box)input=native;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(hint?.Foreground is not SolidColorBrush hintBrush || hintBrush.Color!=Color.FromArgb(128,170,34,85)
            || hint.Opacity!=1 || hint.FontSize!=23 || hint.Visibility!=Visibility.Visible)throw new Exception("Rendered placeholder color/size/visibility mismatch.");
        if(input?.Foreground is not SolidColorBrush textBrush || textBrush.Color!=Color.FromArgb(128,0,255,0))throw new Exception("Entered text color incorrectly changed.");
        input.Text="Hello";
        if(hint.Visibility!=Visibility.Collapsed||box.Text!="Hello")throw new Exception("Placeholder remained visible while typing.");
        input.Text="";
        if(hint.Visibility!=Visibility.Visible||box.Text!="")throw new Exception("Placeholder did not return after clearing.");
        Console.WriteLine("LOCAL_PLACEHOLDER_COLOR_VISUAL_OK");
    }
}

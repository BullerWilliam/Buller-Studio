using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Globalization;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var auto=new SceneNode {Type="TextButton",Name="Auto",Text="Auto",Size=[100,40,0]};
        var fixedColor=new SceneNode {Type="TextButton",Name="Fixed",Text="Fixed",AutoButtonColor=false,Position=[0,50,0],Size=[100,40,0]};
        var image=new SceneNode {Type="ImageButton",Name="Image",Asset="missing.png",Position=[0,100,0],Size=[100,40,0]};
        var hoverImage=new SceneNode {Type="ImageButton",Name="HoverImage",HoverImage="missing.png",Position=[110,0,0],Size=[100,40,0]};
        scene.Gui.Children[0].Children.AddRange([auto,fixedColor,image,hoverImage]);
        var viewport=GuiRenderService.Render(scene,true,240,180);
        viewport.Measure(new Size(240,180));
        viewport.Arrange(new Rect(0,0,240,180));
        viewport.UpdateLayout();
        var converters=new Dictionary<string,IMultiValueConverter>();
        var pending=new Stack<(DependencyObject Visual,string? Owner)>();
        pending.Push((viewport,null));
        while(pending.TryPop(out var entry))
        {
            var owner=entry.Visual is Border {Tag:SceneNode node}?node.Name:entry.Owner;
            if(entry.Visual is Button button && owner is not null)
            {
                button.ApplyTemplate();
                var chrome=(Border)button.Template.FindName("LocalButtonChrome",button);
                var binding=BindingOperations.GetMultiBinding(chrome,Border.BackgroundProperty);
                converters.Add(owner,binding?.Converter ?? throw new Exception("Missing bound color converter."));
            }
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(entry.Visual);i++)
                pending.Push((VisualTreeHelper.GetChild(entry.Visual,i),owner));
        }
        var brush=new SolidColorBrush(Color.FromArgb(120,200,100,50));
        Color State(string name,bool hover,bool press,bool enabled)=>
            ((SolidColorBrush)converters[name].Convert([brush,hover,press,enabled],typeof(Brush),null!,CultureInfo.InvariantCulture)).Color;
        var normal=brush.Color;
        if(State("Auto",false,false,true)!=normal || State("Auto",true,false,true).R!=176
            || State("Auto",true,true,true).R!=144 || State("Auto",true,true,true).A!=120
            || State("Auto",true,true,false)!=normal
            || State("Fixed",true,true,true)!=normal || State("Image",true,true,true)!=normal
            || State("HoverImage",true,false,true)!=normal || State("HoverImage",true,true,true).R!=144)
            throw new Exception("Auto button color state mismatch.");
        Console.WriteLine("LOCAL_AUTO_BUTTON_COLOR_VISUAL_OK");
    }
}

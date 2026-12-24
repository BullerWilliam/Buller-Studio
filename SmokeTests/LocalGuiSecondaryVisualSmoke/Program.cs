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
        var text=new SceneNode {Type="TextButton",Name="Text",Text="Text",Size=[100,40,0]};
        var image=new SceneNode {Type="ImageButton",Name="Image",Position=[0,50,0],Size=[100,40,0]};
        var disabled=new SceneNode {Type="TextButton",Name="Disabled",GuiInteractable=false,Position=[0,100,0],Size=[100,40,0]};
        scene.Gui.Children[0].Children.AddRange([text,image,disabled]);
        var viewport=GuiRenderService.Render(scene,true,240,180);
        viewport.Measure(new Size(240,180));
        viewport.Arrange(new Rect(0,0,240,180));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        var count=0;
        while(pending.TryPop(out var visual))
        {
            if(visual is Button button)
            {
                var owner=GuiRenderService.FindLocalGuiButton(viewport,button);
                if(button.IsEnabled ? owner!=text && owner!=image : owner is not null)
                    throw new Exception("Native tagged button resolution mismatch.");
                count++;
            }
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(count!=3 || GuiRenderService.FindLocalGuiButton(viewport,new Button()) is not null
            || GuiRenderService.FindLocalGuiButton(viewport,viewport) is not null)
            throw new Exception("Native visual isolation mismatch.");
        Console.WriteLine("LOCAL_GUI_SECONDARY_VISUAL_OK");
    }
}

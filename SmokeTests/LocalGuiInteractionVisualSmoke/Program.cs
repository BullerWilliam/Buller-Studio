using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var button=new SceneNode {Type="TextButton",Name="Disabled",GuiInteractable=false,Text="Disabled",Size=[100,40,0]};
        var normal=new SceneNode {Type="TextButton",Name="Normal",Text="Normal",Position=[0,50,0],Size=[100,40,0]};
        scene.Gui.Children[0].Children.AddRange([button,normal]);
        var viewport=GuiRenderService.Render(scene,true,240,180);
        viewport.Measure(new Size(240,180));
        viewport.Arrange(new Rect(0,0,240,180));
        viewport.UpdateLayout();
        var states=GuiRenderService.ReadLocalGuiInteractionStates(viewport);
        if(states.Count!=0) throw new Exception("Unattached visual should not report hovered GUI samples.");
        var nativeButtons=new List<Button>();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        while(pending.TryPop(out var visual))
        {
            if(visual is Button current)nativeButtons.Add(current);
            for(int i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(visual);i++)
                pending.Push(System.Windows.Media.VisualTreeHelper.GetChild(visual,i));
        }
        if(nativeButtons.Count!=2 || nativeButtons.Count(b=>!b.IsEnabled)!=1)
            throw new Exception("Native button interactability mismatch.");
        Console.WriteLine("LOCAL_GUI_INTERACTION_VISUAL_OK");
    }
}

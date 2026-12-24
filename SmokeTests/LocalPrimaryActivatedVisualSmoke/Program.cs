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
        var button=new SceneNode {Type="TextButton",Name="Button",Text="Button",Size=[100,40,0]};
        scene.Gui.Children[0].Children.Add(button);
        var script=new GameScript {Source="""
local b=game.StarterGui.ScreenGui.Button
b.Activated:Connect(function(input,count)
    assert(typeof(input)=="InputObject" and input.Position.X==22 and input.Position.Y==24 and count==0)
    print("ACT")
end)
b.MouseButton1Click:Connect(function(...) assert(select("#",...)==0); print("CLICK") end)
"""};
        scene.Scripts.Add(script);
        var logs=new List<string>();
        var runtime=new LuaXRuntime(scene,output:logs.Add);
        runtime.Run(script.Id);
        var view=GuiRenderService.Render(scene,true,180,100,activated:node=>runtime.InvokeLocalGuiNativeActivated(node.Id));
        view.Measure(new Size(180,100));view.Arrange(new Rect(0,0,180,100));view.UpdateLayout();
        var pending=new Stack<DependencyObject>();pending.Push(view);
        Button? native=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is Button item){native=item;break;}
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(native is null)throw new Exception("Native button missing.");
        var point=new Point(22,24);
        if(GuiRenderService.ResolveLocalGuiMouseButton(view,view.InputHitTest(point) as DependencyObject,point)!=button)
            throw new Exception("Native mouse target missing.");
        runtime.BeginLocalGuiPrimaryActivationPress(button.Id,20,20,0);
        var token=runtime.EndLocalGuiPrimaryActivationPress(button.Id,point.X,point.Y);
        native.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        native.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        runtime.CompleteLocalGuiPrimaryRelease(token);
        if(!logs.Where(x=>x is "ACT" or "CLICK").SequenceEqual(["ACT","CLICK"]))throw new Exception(string.Join(Environment.NewLine,logs));
        Console.WriteLine("LOCAL_PRIMARY_ACTIVATED_VISUAL_OK");
    }
}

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
        foreach(var style in new[]{"Offset","Scale","CustomOffset","CustomScale"})
        {
            var scene=new GameProject();var handle=new SceneNode {Type="Frame",Name="Handle",Size=[60,40,0],Position=[20,30,0],PositionScale=[.1f,.2f],BorderSizePixel=0};
            var detector=new SceneNode {Type="UIDragDetector",Name="Drag",GuiDragResponseStyle=style,GuiDragStyle="TranslateLine",GuiDragMinOffset=[-10,-20],GuiDragMaxOffset=[20,30],GuiDragMinScale=[-.1f,-.2f],GuiDragMaxScale=[.2f,.3f]};
            handle.Children.Add(detector);scene.Gui.Children[0].Children.Add(handle);
            var view=GuiRenderService.Render(scene,true,200,100,propertyChanged:(_,_)=>{});
            view.Measure(new Size(200,100));view.Arrange(new Rect(0,0,200,100));view.UpdateLayout();
            var pending=new Stack<DependencyObject>();pending.Push(view);FrameworkElement? visual=null;
            while(pending.TryPop(out var item))
            {
                if(item is FrameworkElement element&&ReferenceEquals(element.Tag,handle)){visual=element;break;}
                for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)pending.Push(VisualTreeHelper.GetChild(item,i));
            }
            if(visual is null)throw new Exception("Rendered handle missing.");
            var left=Canvas.GetLeft(visual);var top=Canvas.GetTop(visual);var initialPos=handle.Position.ToArray();var initialScale=handle.PositionScale.ToArray();var events=new List<string>();
            GuiRenderService.ApplyLocalGuiDragResponse(visual,handle,detector,left,top,initialScale,initialPos,[0,0],[0,0],100,50,200,100,(node,property)=>events.Add(node.Name+":"+property));
            var custom=style.StartsWith("Custom",StringComparison.Ordinal);var scale=style.EndsWith("Scale",StringComparison.Ordinal);var px=scale?40:20;var py=scale?20:10;
            if(Math.Abs(Canvas.GetLeft(visual)-(left+(custom?0:px)))>.001||Math.Abs(Canvas.GetTop(visual)-(top+(custom?0:py)))>.001)throw new Exception("Bounded visual motion mismatch.");
            if(Math.Abs(detector.GuiDragTranslationScale[0]-(scale?.2:0))>.001||Math.Abs(detector.GuiDragTranslationScale[1]-(scale?.2:0))>.001||Math.Abs(detector.GuiDragTranslationOffset[0]-(scale?0:20))>.001||Math.Abs(detector.GuiDragTranslationOffset[1]-(scale?0:10))>.001||!events.SequenceEqual(custom?new[]{"Drag:DragUDim2"}:new[]{"Handle:Position","Drag:DragUDim2"}))throw new Exception("Bounded state publication mismatch.");
            GuiRenderService.ApplyLocalGuiDragResponse(visual,handle,detector,left,top,initialScale,initialPos,[0,0],[0,0],0,0,200,100,(_,_)=>{});
            if(Math.Abs(Canvas.GetLeft(visual)-left)>.001||Math.Abs(Canvas.GetTop(visual)-top)>.001||detector.GuiDragTranslationScale.Any(x=>x!=0)||detector.GuiDragTranslationOffset.Any(x=>x!=0))throw new Exception("Returning to start did not restore drag state.");
        }
        Console.WriteLine("LOCAL_GUI_DRAG_BOUNDS_VISUAL_OK");
    }
}

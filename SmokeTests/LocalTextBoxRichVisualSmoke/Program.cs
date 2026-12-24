using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();var box=new SceneNode {Type="TextBox",Name="Box",GuiRichText=true,Text="<font color='#FF0000' size='30'>Hi</font>",ClearTextOnFocus=false,Size=[180,65,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextBox",Name="Stroke",GuiRichText=true,Text="<b>Stroke</b>",ClearTextOnFocus=false,GuiTextStrokeTransparency=0,Size=[180,65,0],Position=[0,80,0],BorderSizePixel=0};
        box.Children.Add(new SceneNode {Type="UIShadow",ShadowMode="Text",Color="#000000"});
        scene.Gui.Children[0].Children.AddRange([box,stroke]);
        var view=GuiRenderService.Render(scene,true,220,160,textChanged:(_,_)=>{});
        var root=new Grid();root.Children.Add(view);var focusSink=new Button {Content="Focus sink",Width=100,Height=25,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom};root.Children.Add(focusSink);
        var window=new Window {Content=root,Width=260,Height=240,ShowInTaskbar=false};
        try
        {
            window.Show();window.Activate();window.UpdateLayout();
            void Pump()=>window.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
            focusSink.Focus();Pump();
            var pending=new Stack<DependencyObject>();pending.Push(view);TextBox? input=null;TextBox? strokeInput=null;TextBlock? rich=null;TextBlock? shadow=null;FrameworkElement? strokeVisual=null;
            while(pending.TryPop(out var item))
            {
                if(item is TextBox native&&ReferenceEquals(native.Tag,box))input=native;
                if(item is TextBox nativeStroke&&ReferenceEquals(nativeStroke.Tag,stroke))strokeInput=nativeStroke;
                if(item is TextBlock {Tag:"LocalTextBoxRich"} block&&block.Text=="Hi")
                {
                    if(block.Parent is Grid grid&&grid.Children.OfType<TextBox>().Any())rich=block;
                    else shadow=block;
                }
                if(item is FrameworkElement candidate&&item.GetType().Name=="StrokeTextVisual")strokeVisual=candidate;
                for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)pending.Push(VisualTreeHelper.GetChild(item,i));
            }
            if(input is null||strokeInput is null||rich is null||shadow is null||strokeVisual is null)throw new Exception("Rich TextBox visuals missing.");
            bool Transparent(TextBox element)=>element.Foreground is SolidColorBrush brush&&brush.Color.A==0;
            if(input.Text!=box.Text||rich.Visibility!=Visibility.Visible||rich.Inlines.OfType<Run>().Single().FontSize!=30||!Transparent(input)||shadow.Text!="Hi")throw new Exception("Unfocused rich input display mismatch.");
            var probe=strokeVisual.GetType().GetMethod("CreateMeasurementProbe")!;
            if(((TextBlock)probe.Invoke(strokeVisual,null)!).Text!="Stroke"||!Transparent(strokeInput))throw new Exception("Unfocused rich stroke mismatch.");
            var initial=GuiRenderService.GetGuiTextMetrics(view,box);
            if(!input.Focus())throw new Exception("Native TextBox focus unavailable.");Pump();
            if(!input.IsKeyboardFocusWithin||rich.Visibility!=Visibility.Collapsed||Transparent(input)||shadow.Text!=box.Text||input.Text!=box.Text)throw new Exception("Focused rich input did not reveal XML.");
            input.Text="<i>Edited</i>";input.Select(3,6);
            if(input.SelectedText!="Edited")throw new Exception("Native XML selection mismatch.");
            focusSink.Focus();Pump();
            if(input.IsKeyboardFocusWithin||rich.Text!="Edited"||rich.Visibility!=Visibility.Visible||!Transparent(input)||shadow.Text!="Edited"||rich.Inlines.OfType<Run>().Single().FontStyle!=FontStyles.Italic)throw new Exception("Blur did not reparse edited markup.");
            if(!strokeInput.Focus())throw new Exception("Native stroke input focus unavailable.");Pump();
            if(((TextBlock)probe.Invoke(strokeVisual,null)!).Text!="<b>Stroke</b>"||Transparent(strokeInput))throw new Exception("Focused stroke XML mismatch.");
            focusSink.Focus();Pump();
            if(((TextBlock)probe.Invoke(strokeVisual,null)!).Text!="Stroke"||!Transparent(strokeInput))throw new Exception("Stroke blur mismatch.");
            Console.WriteLine("LOCAL_TEXTBOX_RICH_VISUAL_OK");
        }
        finally {window.Close();}
    }
}

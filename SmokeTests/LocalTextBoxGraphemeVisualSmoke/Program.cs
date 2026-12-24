using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();var plain=new SceneNode {Type="TextBox",Name="Plain",Text="A👩‍👩‍👧‍👦é",MaxVisibleGraphemes=2,ClearTextOnFocus=false,Size=[180,55,0],BorderSizePixel=0};
        var rich=new SceneNode {Type="TextBox",Name="Rich",GuiRichText=true,Text="<b>A</b><i>👋Z</i>",MaxVisibleGraphemes=2,ClearTextOnFocus=false,Size=[180,55,0],Position=[0,60,0],BorderSizePixel=0};
        var placeholder=new SceneNode {Type="TextBox",Name="Placeholder",PlaceholderText="🇩🇰Z",MaxVisibleGraphemes=1,Size=[180,55,0],Position=[0,120,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextBox",Name="Stroke",Text="ABCDE",MaxVisibleGraphemes=0,GuiTextStrokeTransparency=0,Size=[120,45,0],Position=[190,0,0],BorderSizePixel=0};
        plain.Children.Add(new SceneNode {Type="UIShadow",ShadowMode="Text",Color="#000000"});
        scene.Gui.Children[0].Children.AddRange([plain,rich,placeholder,stroke]);
        var view=GuiRenderService.Render(scene,true,340,185,textChanged:(_,_)=>{});var root=new Grid();root.Children.Add(view);
        var sink=new Button {Content="Focus sink",Width=100,Height=25,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom};root.Children.Add(sink);
        var window=new Window {Content=root,Width=380,Height=260,ShowInTaskbar=false};
        try
        {
            window.Show();window.Activate();window.UpdateLayout();void Pump()=>window.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);sink.Focus();Pump();
            var pending=new Stack<DependencyObject>();pending.Push(view);var inputs=new Dictionary<SceneNode,TextBox>();TextBlock? shadow=null;FrameworkElement? strokeVisual=null;
            while(pending.TryPop(out var item))
            {
                if(item is TextBox input&&input.Tag is SceneNode owner)inputs[owner]=input;
                if(item is TextBlock {Tag:"LocalTextBoxRich"} block&&block.Text==plain.Text&&block.Parent is Grid grid&&!grid.Children.OfType<TextBox>().Any())shadow=block;
                if(item is FrameworkElement candidate&&item.GetType().Name=="StrokeTextVisual")strokeVisual=candidate;
                for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)pending.Push(VisualTreeHelper.GetChild(item,i));
            }
            TextBlock Display(SceneNode node,string tag="LocalTextBoxRich")=>((Grid)inputs[node].Parent).Children.OfType<TextBlock>().Single(block=>Equals(block.Tag,tag));
            bool Hidden(Run run)=>run.Foreground is SolidColorBrush brush&&brush.Color.A==0;
            void Check(TextBlock block,string visible,string hidden)
            {
                var runs=block.Inlines.OfType<Run>().ToArray();if(string.Concat(runs.Where(run=>!Hidden(run)).Select(run=>run.Text))!=visible||string.Concat(runs.Where(Hidden).Select(run=>run.Text))!=hidden)throw new Exception("TextBox grapheme visibility mismatch.");
            }
            Check(Display(plain),"A👩‍👩‍👧‍👦","é");Check(Display(rich),"A👋","Z");Check(Display(placeholder,"LocalTextBoxPlaceholder"),"🇩🇰","Z");
            if(shadow is null||strokeVisual is null)throw new Exception("Shadow/stroke visual missing.");Check(shadow,"A👩‍👩‍👧‍👦","é");
            var strokeProbe=(TextBlock)strokeVisual.GetType().GetMethod("CreateMeasurementProbe")!.Invoke(strokeVisual,null)!;if(strokeProbe.Text!="ABCDE")throw new Exception("Outlined text measurement lost hidden characters.");
            var limited=GuiRenderService.GetGuiTextMetrics(view,plain);plain.MaxVisibleGraphemes=1;GuiRenderService.RefreshLocalTextBoxGraphemeDisplay(inputs[plain]);window.UpdateLayout();var changed=GuiRenderService.GetGuiTextMetrics(view,plain);
            if(limited.Width<=0||Math.Abs(limited.Width-changed.Width)>.5||Math.Abs(limited.Height-changed.Height)>.5)throw new Exception("Grapheme limit altered full text metrics.");
            Check(Display(plain),"A","👩‍👩‍👧‍👦é");Check(shadow,"A","👩‍👩‍👧‍👦é");
            if(!inputs[plain].Focus())throw new Exception("Actual native focus unavailable.");Pump();plain.MaxVisibleGraphemes=0;GuiRenderService.RefreshLocalTextBoxGraphemeDisplay(inputs[plain]);
            if(!inputs[plain].IsKeyboardFocusWithin||inputs[plain].Text!=plain.Text||Display(plain).Visibility!=Visibility.Collapsed)throw new Exception("Limit update disrupted native editing.");
            sink.Focus();Pump();Check(Display(plain),"",plain.Text);Check(shadow,"",plain.Text);
            plain.MaxVisibleGraphemes=-1;GuiRenderService.RefreshLocalTextBoxGraphemeDisplay(inputs[plain]);if(Display(plain).Visibility!=Visibility.Collapsed)throw new Exception("Disabled limit kept overlay visible.");
            Console.WriteLine("LOCAL_TEXTBOX_GRAPHEME_VISUAL_OK");
        }
        finally {window.Close();}
    }
}

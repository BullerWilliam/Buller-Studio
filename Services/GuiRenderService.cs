using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using System.Windows.Input;
using System.Windows.Data;
using System.Windows.Documents;
using System.Globalization;
using System.Text.Json;
using MeshBuilder = HelixToolkit.SharpDX.Core.MeshBuilder;
using Vector3 = System.Numerics.Vector3;
using BullerStudio.Models;

namespace BullerStudio.Services;

public static class GuiRenderService
{
    private static readonly ConditionalWeakTable<System.Windows.Threading.Dispatcher,ControlTemplate> localScrollInsetViewerTemplates=new();
    private static ControlTemplate LocalScrollInsetViewerTemplate()=>localScrollInsetViewerTemplates.GetValue(System.Windows.Threading.Dispatcher.CurrentDispatcher,_=>
    {
        var resources=(ResourceDictionary)Application.LoadComponent(new Uri("/BullerStudio;component/Controls/LocalScrollInsetResources.xaml",UriKind.Relative));
        return (ControlTemplate)resources["LocalScrollInsetViewer"];
    });
    private sealed class LocalCanvasGroupTintEffect : ShaderEffect
    {
        private static readonly Lazy<PixelShader> shader=new(()=>
        {
            var value=new PixelShader();
            using var stream=new MemoryStream(LocalCanvasGroupTintShader.Bytecode(),false);
            value.SetStreamSource(stream);
            value.Freeze();
            return value;
        });

        public static readonly DependencyProperty InputProperty=RegisterPixelShaderSamplerProperty(nameof(Input),typeof(LocalCanvasGroupTintEffect),0);
        public static readonly DependencyProperty TintProperty=DependencyProperty.Register(nameof(Tint),typeof(Color),typeof(LocalCanvasGroupTintEffect),
            new PropertyMetadata(Colors.White,PixelShaderConstantCallback(0)));

        public Brush Input {get=>(Brush)GetValue(InputProperty);set=>SetValue(InputProperty,value);}
        public Color Tint {get=>(Color)GetValue(TintProperty);set=>SetValue(TintProperty,value);}

        public LocalCanvasGroupTintEffect()
        {
            PixelShader=shader.Value;
            UpdateShaderValue(InputProperty);
            UpdateShaderValue(TintProperty);
        }

        protected override Freezable CreateInstanceCore()=>new LocalCanvasGroupTintEffect();
    }

    private static readonly ConditionalWeakTable<System.Windows.Threading.Dispatcher,ControlTemplate> localTintedScrollBarTemplates=new();
    private static ControlTemplate LocalTintedScrollBarTemplate()=>localTintedScrollBarTemplates.GetValue(System.Windows.Threading.Dispatcher.CurrentDispatcher,_=>
    {
        var resources=(ResourceDictionary)Application.LoadComponent(new Uri("/BullerStudio;component/Controls/LocalScrollBarResources.xaml",UriKind.Relative));
        return (ControlTemplate)resources["LocalTintedScrollBar"];
    });

    private static readonly HashSet<string> Components = ["UICorner", "UIOutline", "UIStroke", "UIGradient", "UIShadow", "UIBlur", "UIPadding", "UIScale", "UIListLayout", "UIGridLayout", "UITableLayout", "UIPageLayout", "UIAspectRatio", "UIAspectRatioConstraint", "UISizeConstraint", "UITextSizeConstraint", "UIFlexItem", "UIDragDetector"];

    public static void SetLocalMouseIconVisibility(FrameworkElement surface, bool enabled, Cursor? originalCursor, bool originalForceCursor)
    {
        surface.Cursor = enabled ? originalCursor : Cursors.None;
        surface.ForceCursor = enabled ? originalForceCursor : true;
        if (surface.IsMouseOver) Mouse.UpdateCursor();
    }

    private sealed class LocalTextBoxDisplayHooks(Action update)
    {
        public Action Update {get;}=update;
        public Action? UpdateShadows {get;set;}
    }
    private static readonly ConditionalWeakTable<TextBox,LocalTextBoxDisplayHooks> localTextBoxDisplayHooks=new();
    public static bool RefreshLocalTextBoxGraphemeDisplay(TextBox? input)
    {
        if(input is null||!localTextBoxDisplayHooks.TryGetValue(input,out var hooks))return false;
        hooks.Update();hooks.UpdateShadows?.Invoke();return true;
    }

    public static (string Text, int Start, int Length, bool Focused) ReadLocalTextBoxSelection(TextBox? input) => input is null
        ? (string.Empty, 0, 0, false)
        : (input.Text, input.SelectionStart, input.SelectionLength, input.IsKeyboardFocusWithin);

    public static void ApplyLocalTextBoxSelection(TextBox? input, int start, int length)
    {
        if (input is { IsKeyboardFocusWithin: true }) input.Select(start, length);
    }

    public static IReadOnlyList<(SceneNode Node, string State)> ReadLocalGuiInteractionStates(Canvas viewport)
    {
        var samples = new List<(SceneNode, string)>();
        if (!viewport.IsMouseOver) return samples;
        var leftPressed = Mouse.LeftButton == MouseButtonState.Pressed;
        var seen = new HashSet<SceneNode>();
        var pending = new Stack<DependencyObject>();
        pending.Push(viewport);
        while (pending.TryPop(out var item))
        {
            if (item is UIElement element && (element.Visibility != Visibility.Visible || !element.IsMouseOver)) continue;
            if (item is Border { Tag: SceneNode node } border && seen.Add(node)
                && node.Type is ("Frame" or "TextLabel" or "TextButton" or "TextBox" or "ImageLabel" or "ImageButton"
                    or "CanvasGroup" or "UICanvasGroup" or "ScrollingFrame" or "ViewportFrame" or "VideoFrame" or "InputActionLabel"))
            {
                var button = (border.Child as Grid)?.Children.OfType<Button>().FirstOrDefault();
                if (node.GuiInteractable)
                    samples.Add((node, (button is not null ? button.IsPressed : leftPressed) ? "Press" : "Hover"));
            }
            for (var i = VisualTreeHelper.GetChildrenCount(item) - 1; i >= 0; i--)
                pending.Push(VisualTreeHelper.GetChild(item, i));
        }
        return samples;
    }

    public static (SceneNode Layout,SceneNode Parent)? FindLocalPageWheelTarget(Canvas viewport,DependencyObject? source,Point point)
        =>FindLocalPageInputTarget(viewport,source,point,false) is {} target?(target.Layout,target.Parent):null;

    public static (SceneNode Layout,SceneNode Parent,SceneNode Page,Border Visual)? FindLocalPageTouchTarget(Canvas viewport,DependencyObject? source,Point point)
        =>FindLocalPageInputTarget(viewport,source,point,true);

    private static (SceneNode Layout,SceneNode Parent,SceneNode Page,Border Visual)? FindLocalPageInputTarget(Canvas viewport,DependencyObject? source,Point point,bool touch)
    {
        (SceneNode Layout,SceneNode Parent,SceneNode Page,Border Visual)? Find(DependencyObject? start)
        {
            (SceneNode Layout,SceneNode Parent,SceneNode Page,Border Visual)? target=null;
            for(var current=start;current is not null;)
            {
                if(ReferenceEquals(current,viewport))return target;
                if(touch&&target is null&&current is (ButtonBase or TextBoxBase or ScrollViewer))return null;
                if(target is null && current is Border {Tag:SceneNode parent,Visibility:Visibility.Visible} border
                    && parent.Children.FirstOrDefault(node=>node.Type=="UIPageLayout") is {} layout
                    && (touch?layout.TouchInputEnabled:layout.ScrollWheelInputEnabled)
                    && GetVisibleLocalPage(viewport,layout,parent) is {} page)target=(layout,parent,page,border);
                current=current switch
                {
                    Visual or Visual3D=>VisualTreeHelper.GetParent(current),
                    FrameworkContentElement content=>content.Parent,
                    ContentElement content=>ContentOperations.GetParent(content),
                    _=>null
                };
            }
            return null;
        }
        if(!double.IsFinite(point.X)||!double.IsFinite(point.Y)||point.X<0||point.Y<0
            ||point.X>=viewport.ActualWidth||point.Y>=viewport.ActualHeight)return null;
        var sourceTarget=Find(source);
        var hitTarget=Find(viewport.InputHitTest(point) as DependencyObject);
        return sourceTarget is {} target && hitTarget is {} hit && ReferenceEquals(target.Layout,hit.Layout)
            && ReferenceEquals(target.Parent,hit.Parent)&&ReferenceEquals(target.Page,hit.Page)&&ReferenceEquals(target.Visual,hit.Visual)?target:null;
    }

    public static SceneNode? ResolveLocalGuiMouseButton(Canvas viewport,DependencyObject? source,Point point)
    {
        if(!double.IsFinite(point.X)||!double.IsFinite(point.Y)||point.X<0||point.Y<0
            ||point.X>=viewport.ActualWidth||point.Y>=viewport.ActualHeight)return null;
        var owner=FindLocalGuiButton(viewport,source);
        if(owner is null)return null;
        var hit=FindLocalGuiButton(viewport,viewport.InputHitTest(point) as DependencyObject);
        return ReferenceEquals(owner,hit)?owner:null;
    }

    public static SceneNode? FindLocalGuiButton(Canvas viewport,DependencyObject? source)
    {
        Button? button=null;
        SceneNode? owner=null;
        for(var current=source;current is not null;)
        {
            if(ReferenceEquals(current,viewport))return button is {IsEnabled:true} && owner is {GuiInteractable:true}?owner:null;
            if(button is null && current is Button control)button=control;
            if(button is not null && owner is null && current is FrameworkElement {Tag:SceneNode node} && node.Type is ("TextButton" or "ImageButton"))owner=node;
            current=current switch
            {
                Visual or Visual3D=>VisualTreeHelper.GetParent(current),
                FrameworkContentElement content=>content.Parent,
                ContentElement content=>ContentOperations.GetParent(content),
                _=>null
            };
        }
        return null;
    }

    public static Canvas Render(GameProject project, bool isInteractive, double viewportWidth, double viewportHeight, string? selectedId = null, Action<SceneNode>? activated = null, Action<SceneNode, string>? textChanged = null, SceneNode? screenGuiRoot = null, Action<SceneNode, string>? propertyChanged = null, Action<SceneNode, string, double, double>? dragSignal = null, Action<SceneNode, string>? mouseButtonSignal = null, Action<SceneNode, string, bool>? textFocusSignal = null)
    {
        var canvas = new Canvas { Background = Brushes.Transparent, ClipToBounds = true, IsHitTestVisible = isInteractive };
        var width = double.IsFinite(viewportWidth) && viewportWidth > 0 ? viewportWidth : 1280;
        var height = double.IsFinite(viewportHeight) && viewportHeight > 0 ? viewportHeight : 800;
        foreach (var screen in (screenGuiRoot ?? project.Gui).Children.Where(node => node.Type == "ScreenGui" && node.Enabled && node.Visible).OrderBy(node => node.DisplayOrder))
        {
            var screenCanvas = new Canvas { Tag = screen, Width = width, Height = height, Background = Brushes.Transparent };
            AddChildren(screenCanvas, screen, project, width, height, selectedId, activated, textChanged, propertyChanged, dragSignal, mouseButtonSignal, textFocusSignal);
            if (screen.Id == selectedId)
            {
                var outline = new Border { Width = width, Height = height, BorderBrush = new SolidColorBrush(Color.FromRgb(74, 163, 255)), BorderThickness = new Thickness(2), IsHitTestVisible = false };
                Canvas.SetLeft(outline, 0);
                Canvas.SetTop(outline, 0);
                screenCanvas.Children.Add(outline);
            }
            Panel.SetZIndex(screenCanvas, screen.DisplayOrder);
            canvas.Children.Add(screenCanvas);
        }
        return canvas;
    }

    public static (double Width, double Height, bool Fits) GetGuiTextMetrics(Canvas viewport, SceneNode target)
    {
        if (viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0 || target.Type is not ("TextLabel" or "TextButton" or "TextBox"))
            return (0, 0, false);
        var pending = new Stack<DependencyObject>();
        pending.Push(viewport);
        while (pending.TryPop(out var item))
        {
            if (item is UIElement { Visibility: not Visibility.Visible }) continue;
            if (item is Border root && ReferenceEquals(root.Tag, target) && root.Child is Grid content)
            {
                var width = content.RenderSize.Width;
                var height = content.RenderSize.Height;
                TextBlock? probe = null;
                if (target.Type == "TextLabel")
                {
                    var labelElements=content.Children.OfType<Grid>().SelectMany(grid=>grid.Children.OfType<FrameworkElement>()).Concat(content.Children.OfType<FrameworkElement>());
                    if (labelElements.OfType<TextBlock>().FirstOrDefault() is { } label)
                    {
                        probe = CopyTextMeasurement(label);
                        width -= label.Padding.Left + label.Padding.Right;
                        height -= label.Padding.Top + label.Padding.Bottom;
                    }
                    else if (labelElements.OfType<StrokeTextVisual>().FirstOrDefault() is { } stroke)
                        probe = stroke.CreateMeasurementProbe();
                }
                else if (target.Type == "TextButton" && content.Children.OfType<Button>().FirstOrDefault() is { } button)
                {
                    width = button.RenderSize.Width - button.Padding.Left - button.Padding.Right - button.BorderThickness.Left - button.BorderThickness.Right;
                    height = button.RenderSize.Height - button.Padding.Top - button.Padding.Bottom - button.BorderThickness.Top - button.BorderThickness.Bottom;
                    probe = button.Content switch
                    {
                        TextBlock textBlock => CopyTextMeasurement(textBlock),
                        StrokeTextVisual stroke => stroke.CreateMeasurementProbe(),
                        _ => CreateControlMeasurement(button, target.Text, TextWrapping.NoWrap)
                    };
                }
                else if (target.Type == "TextBox")
                {
                    var input = content.Children.OfType<Grid>().SelectMany(grid => grid.Children.OfType<TextBox>()).FirstOrDefault();
                    if (input is null) return (0, 0, false);
                    width = input.RenderSize.Width - input.Padding.Left - input.Padding.Right - input.BorderThickness.Left - input.BorderThickness.Right;
                    height = input.RenderSize.Height - input.Padding.Top - input.Padding.Bottom - input.BorderThickness.Top - input.BorderThickness.Bottom;
                    if (input.Template?.FindName("PART_ContentHost", input) is ScrollViewer scroll && scroll.ViewportWidth > 0 && scroll.ViewportHeight > 0)
                    {
                        width = scroll.ViewportWidth;
                        height = scroll.ViewportHeight;
                    }
                    if((target.GuiRichText||target.MaxVisibleGraphemes>=0)&&!input.IsKeyboardFocusWithin&&input.Parent is Grid textBoxGrid)
                    {
                        if(textBoxGrid.Children.OfType<TextBlock>().FirstOrDefault(block=>Equals(block.Tag,"LocalTextBoxRich")) is {} richDisplay)
                            probe=CopyTextMeasurement(richDisplay);
                        else if(textBoxGrid.Children.OfType<StrokeTextVisual>().FirstOrDefault() is {} richStroke)
                            probe=richStroke.CreateMeasurementProbe();
                    }
                    probe ??= CreateControlMeasurement(input, input.Text, input.TextWrapping);
                }
                if (probe is null) return (0, 0, false);
                if (string.IsNullOrEmpty(probe.Text)) return (0, 0, true);
                width = Math.Max(0, width);
                height = Math.Max(0, height);
                probe.Measure(new Size(probe.TextWrapping == TextWrapping.NoWrap ? double.PositiveInfinity : Math.Max(1, width), double.PositiveInfinity));
                var bounds = probe.DesiredSize;
                var transform = root.TransformToAncestor(viewport);
                var origin = transform.Transform(new Point(0, 0));
                var scaleX = (transform.Transform(new Point(1, 0)) - origin).Length;
                var scaleY = (transform.Transform(new Point(0, 1)) - origin).Length;
                return (bounds.Width * scaleX, bounds.Height * scaleY, bounds.Width <= width + .5 && bounds.Height <= height + .5);
            }
            for (var i = VisualTreeHelper.GetChildrenCount(item) - 1; i >= 0; i--)
                pending.Push(VisualTreeHelper.GetChild(item, i));
        }
        return (0, 0, false);
    }

    private static TextBlock CopyTextMeasurement(TextBlock source)
    {
        var probe=new TextBlock
        {
            Text = source.Text, FontFamily = source.FontFamily, FontStyle = source.FontStyle, FontWeight = source.FontWeight,
            FontStretch = source.FontStretch, FontSize = source.FontSize, FlowDirection = source.FlowDirection,
            TextWrapping = source.TextWrapping, TextTrimming = TextTrimming.None, LineHeight = source.LineHeight,
            LineStackingStrategy = source.LineStackingStrategy
        };
        if(source.Inlines.OfType<Run>().Any())
        {
            probe.Inlines.Clear();
            foreach(var run in source.Inlines.OfType<Run>())
                probe.Inlines.Add(new Run(run.Text){FontWeight=run.FontWeight,FontStyle=run.FontStyle,FontSize=run.FontSize,
                    FontFamily=run.FontFamily,TextDecorations=run.TextDecorations});
        }
        return probe;
    }

    private static TextBlock CreateControlMeasurement(Control source, string text, TextWrapping wrapping) => new()
    {
        Text = text, FontFamily = source.FontFamily, FontStyle = source.FontStyle, FontWeight = source.FontWeight,
        FontStretch = source.FontStretch, FontSize = source.FontSize, FlowDirection = source.FlowDirection,
        TextWrapping = wrapping, TextTrimming = TextTrimming.None
    };

    private sealed record LocalRenderedPage(SceneNode Layout,SceneNode Parent,SceneNode Page);
    private static readonly ConditionalWeakTable<Canvas,LocalRenderedPage> localRenderedPages=new();

    public static SceneNode? GetVisibleLocalPage(Canvas viewport,SceneNode layout,SceneNode parent)
    {
        if(viewport.ActualWidth<=0||viewport.ActualHeight<=0)return null;
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        while(pending.TryPop(out var visual))
        {
            if(visual is UIElement {Visibility:not Visibility.Visible})continue;
            if(visual is Canvas local && localRenderedPages.TryGetValue(local,out var selected) && ReferenceEquals(selected.Layout,layout) && ReferenceEquals(selected.Parent,parent))
            {
                Rect Bounds(SceneNode node)
                {
                    var g=GetGuiAbsoluteGeometry(viewport,node);
                    return g.Length>=4&&g[2]>0&&g[3]>0?new Rect(g[0],g[1],g[2],g[3]):Rect.Empty;
                }
                var pageBounds=Bounds(selected.Page);
                var parentBounds=Bounds(parent);
                pageBounds.Intersect(parentBounds);
                pageBounds.Intersect(new Rect(0,0,viewport.ActualWidth,viewport.ActualHeight));
                return !pageBounds.IsEmpty&&pageBounds.Width>0&&pageBounds.Height>0?selected.Page:null;
            }
            for(var i=VisualTreeHelper.GetChildrenCount(visual)-1;i>=0;i--)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        return null;
    }

    private sealed record LocalLayoutGeometry(SceneNode Layout,double Width,double Height,double CellWidth,double CellHeight,int Columns,int Rows);
    private static readonly ConditionalWeakTable<Canvas,LocalLayoutGeometry> localLayoutGeometry=new();

    public static double[] GetGuiLayoutGeometry(Canvas viewport,SceneNode target)
    {
        if(viewport.ActualWidth<=0||viewport.ActualHeight<=0)return [0,0,0,0,0,0];
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        while(pending.TryPop(out var item))
        {
            if(item is UIElement {Visibility:not Visibility.Visible})continue;
            if(item is Canvas canvas && localLayoutGeometry.TryGetValue(canvas,out var geometry) && ReferenceEquals(geometry.Layout,target))
            {
                var transform=canvas.TransformToAncestor(viewport);
                var origin=transform.Transform(new Point(0,0));
                var scaleX=(transform.Transform(new Point(1,0))-origin).Length;
                var scaleY=(transform.Transform(new Point(0,1))-origin).Length;
                return [geometry.Width*scaleX,geometry.Height*scaleY,geometry.CellWidth*scaleX,geometry.CellHeight*scaleY,geometry.Columns,geometry.Rows];
            }
            for(int i=VisualTreeHelper.GetChildrenCount(item)-1;i>=0;i--)pending.Push(VisualTreeHelper.GetChild(item,i));
        }
        return [0,0,0,0,0,0];
    }

    public static double[] GetGuiScrollGeometry(Canvas viewport, SceneNode target)
    {
        if (viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0 || target.Type != "ScrollingFrame")
            return [0, 0, 0, 0];
        var pending = new Stack<DependencyObject>();
        pending.Push(viewport);
        while (pending.TryPop(out var item))
        {
            if (item is UIElement { Visibility: not Visibility.Visible }) continue;
            if (item is ScrollViewer scroll && ReferenceEquals(scroll.Tag, target))
            {
                var transform = scroll.TransformToAncestor(viewport);
                var origin = transform.Transform(new Point(0, 0));
                var scaleX = (transform.Transform(new Point(1, 0)) - origin).Length;
                var scaleY = (transform.Transform(new Point(0, 1)) - origin).Length;
                return [scroll.ExtentWidth * scaleX, scroll.ExtentHeight * scaleY, scroll.ViewportWidth * scaleX, scroll.ViewportHeight * scaleY];
            }
            for (var i = VisualTreeHelper.GetChildrenCount(item) - 1; i >= 0; i--)
                pending.Push(VisualTreeHelper.GetChild(item, i));
        }
        return [0, 0, 0, 0];
    }

    public static IReadOnlyList<LocalGuiSelectionCandidate> ReadLocalGuiSelectionCandidates(Canvas viewport)
    {
        var result=new List<LocalGuiSelectionCandidate>();var seen=new HashSet<string>(StringComparer.Ordinal);
        if(viewport.ActualWidth<=0||viewport.ActualHeight<=0)return result;
        var pending=new Stack<DependencyObject>();pending.Push(viewport);
        while(pending.TryPop(out var item))
        {
            if(item is UIElement {Visibility:not Visibility.Visible})continue;
            if(item is Border {Tag:SceneNode node} border&&(IsRenderable(node.Type)||node.Type=="InputActionLabel")&&seen.Add(node.Id))
            {
                Rect Bounds(FrameworkElement element)=>element.TransformToAncestor(viewport).TransformBounds(new Rect(new Point(),element.RenderSize));
                var bounds=Bounds(border);bounds.Intersect(new Rect(0,0,viewport.ActualWidth,viewport.ActualHeight));
                for(var ancestor=VisualTreeHelper.GetParent(border);ancestor is not null&&!ReferenceEquals(ancestor,viewport)&&!bounds.IsEmpty;ancestor=VisualTreeHelper.GetParent(ancestor))
                    if(ancestor is FrameworkElement element&&(element.ClipToBounds||element is ScrollContentPresenter))bounds.Intersect(Bounds(element));
                if(!bounds.IsEmpty&&bounds.Width>0&&bounds.Height>0)result.Add(new(node,bounds.X,bounds.Y,bounds.Width,bounds.Height));
            }
            for(int i=VisualTreeHelper.GetChildrenCount(item)-1;i>=0;i--)pending.Push(VisualTreeHelper.GetChild(item,i));
        }
        return result;
    }

    public static void UpdateLocalGuiSelectionAdorner(Canvas viewport,LocalGuiSelectionCandidate? candidate)
    {
        var highlight=viewport.Children.OfType<Border>().FirstOrDefault(border=>Equals(border.Tag,"LocalGuiSelectionAdorner"));
        if(candidate is not {Valid:true}){if(highlight is not null)viewport.Children.Remove(highlight);return;}
        if(highlight is null)
        {
            highlight=new Border {Tag="LocalGuiSelectionAdorner",BorderBrush=new SolidColorBrush(Color.FromRgb(74,163,255)),BorderThickness=new Thickness(2),IsHitTestVisible=false};
            Panel.SetZIndex(highlight,int.MaxValue);viewport.Children.Add(highlight);
        }
        highlight.Width=candidate.Width;highlight.Height=candidate.Height;Canvas.SetLeft(highlight,candidate.X);Canvas.SetTop(highlight,candidate.Y);
    }

    public static double[] GetGuiAbsoluteGeometry(Canvas viewport, SceneNode target)
    {
        if (viewport.ActualWidth <= 0 || viewport.ActualHeight <= 0) return [0, 0, 0, 0];
        FrameworkElement? visual = null;
        var pending = new Stack<DependencyObject>();
        pending.Push(viewport);
        while (pending.TryPop(out var item))
        {
            if (item is FrameworkElement element && ReferenceEquals(element.Tag, target))
            {
                visual = element;
                break;
            }
            if (item is UIElement { Visibility: not Visibility.Visible }) continue;
            for (var i = VisualTreeHelper.GetChildrenCount(item) - 1; i >= 0; i--)
                pending.Push(VisualTreeHelper.GetChild(item, i));
        }
        if (visual is null || visual.Visibility != Visibility.Visible) return [0, 0, 0, 0];
        var transform = visual.TransformToAncestor(viewport);
        var origin = transform.Transform(new Point(0, 0));
        var width = (transform.Transform(new Point(visual.RenderSize.Width, 0)) - origin).Length;
        var height = (transform.Transform(new Point(0, visual.RenderSize.Height)) - origin).Length;
        var center = transform.Transform(new Point(visual.RenderSize.Width / 2, visual.RenderSize.Height / 2));
        var axis = transform.Transform(new Point(1, 0)) - origin;
        var rotation = Math.Atan2(axis.Y, axis.X) * 180 / Math.PI;
        var authoredRotation = 0d;
        var seen = new HashSet<SceneNode>();
        for (DependencyObject? current = visual; current is not null && !ReferenceEquals(current, viewport); current = VisualTreeHelper.GetParent(current))
            if (current is FrameworkElement { Tag: SceneNode node } && node.Type != "ScreenGui" && seen.Add(node))
                authoredRotation += node.Rotation[2];
        rotation += 360 * Math.Round((authoredRotation - rotation) / 360);
        return [center.X - width / 2, center.Y - height / 2, width, height, rotation];
    }

    public static IReadOnlyList<SceneNode> GetGuiObjectsAtPosition(Canvas canvas, double x, double y)
    {
        var result = new List<SceneNode>();
        if (!double.IsFinite(x) || !double.IsFinite(y) || x < 0 || y < 0
            || x >= canvas.ActualWidth || y >= canvas.ActualHeight) return result;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        VisualTreeHelper.HitTest(canvas,
            visual => visual is UIElement { Visibility: not Visibility.Visible }
                ? HitTestFilterBehavior.ContinueSkipSelfAndChildren : HitTestFilterBehavior.Continue,
            hit =>
            {
                if (hit.VisualHit is Border { Tag: SceneNode node } && seen.Add(node.Id)) result.Add(node);
                return HitTestResultBehavior.Continue;
            },
            new PointHitTestParameters(new Point(x, y)));
        return result;
    }

    public static void AddBillboards(Canvas canvas, GameProject project, Vector3 cameraPosition, Vector3 lookDirection,
        Vector3 upDirection, float fieldOfView, double viewportWidth, double viewportHeight, bool isInteractive,
        Action<SceneNode>? activated = null, Action<SceneNode, string>? textChanged = null, string? selectedId = null, Action<SceneNode, string>? propertyChanged = null, Action<SceneNode, string, double, double>? dragSignal = null, Action<SceneNode, string>? mouseButtonSignal = null, Action<SceneNode, string, bool>? textFocusSignal = null)
    {
        var width = double.IsFinite(viewportWidth) && viewportWidth > 0 ? viewportWidth : 1280;
        var height = double.IsFinite(viewportHeight) && viewportHeight > 0 ? viewportHeight : 800;
        var nodes = GameProjectStore.Flatten(project.Workspace.Children);
        foreach (var billboard in nodes.Where(node => node.Type == "BillboardGui"))
        {
            if (!billboard.Enabled || ResolveBillboardAdornee(project, billboard) is not { } adornee) continue;
            var billboardWidth = Math.Clamp(billboard.SizeScale[0] * width + billboard.Size[0], 1, 4000);
            var billboardHeight = Math.Clamp(billboard.SizeScale[1] * height + billboard.Size[1], 1, 4000);
            var element = new Canvas
            {
                Tag = billboard,
                Width = billboardWidth,
                Height = billboardHeight,
                Background = Brushes.Transparent,
                ClipToBounds = billboard.ClipsDescendants,
                IsHitTestVisible = isInteractive
            };
            AddChildren(element, billboard, project, billboardWidth, billboardHeight, selectedId, activated, textChanged, propertyChanged, dragSignal, mouseButtonSignal, textFocusSignal);
            Panel.SetZIndex(element, billboard.AlwaysOnTop ? int.MaxValue : int.MinValue);
            canvas.Children.Add(element);
        }
        UpdateBillboardPositions(canvas, project, cameraPosition, lookDirection, upDirection, fieldOfView, width, height);
    }

    public static void UpdateBillboardPositions(Canvas canvas, GameProject project, Vector3 cameraPosition, Vector3 lookDirection,
        Vector3 upDirection, float fieldOfView, double viewportWidth, double viewportHeight)
    {
        var width = double.IsFinite(viewportWidth) && viewportWidth > 0 ? viewportWidth : 1280;
        var height = double.IsFinite(viewportHeight) && viewportHeight > 0 ? viewportHeight : 800;
        foreach (var visual in canvas.Children.OfType<Canvas>().Where(item => item.Tag is SceneNode { Type: "BillboardGui" }))
        {
            var billboard = (SceneNode)visual.Tag;
            var adornee = ResolveBillboardAdornee(project, billboard);
            var adorneePosition = adornee is null ? null : BillboardPosition(project, adornee);
            if (!billboard.Enabled || adornee is null || adorneePosition is null || !TryProjectBillboard(ApplyBillboardOffset(adorneePosition, billboard.StudsOffset, billboard.StudsOffsetWorldSpace, lookDirection, upDirection), cameraPosition, lookDirection,
                    upDirection, fieldOfView, width, height, out var screenX, out var screenY, out var distance)
                || billboard.MaxDistance > 0 && distance > billboard.MaxDistance
                || !billboard.AlwaysOnTop && IsWorldGuiOccluded(project, adornee, new Vector3(adorneePosition[0],adorneePosition[1],adorneePosition[2]), cameraPosition))
            {
                visual.Visibility = Visibility.Collapsed;
                continue;
            }
            visual.Visibility = Visibility.Visible;
            Canvas.SetLeft(visual, screenX - visual.Width / 2);
            Canvas.SetTop(visual, screenY - visual.Height / 2);
        }
    }

    public static void AddSurfaceGuis(Canvas canvas, GameProject project, Vector3 cameraPosition, Vector3 lookDirection,
        Vector3 upDirection, float fieldOfView, double viewportWidth, double viewportHeight, bool isInteractive,
        Action<SceneNode>? activated = null, Action<SceneNode, string>? textChanged = null, string? selectedId = null, Action<SceneNode, string>? propertyChanged = null, Action<SceneNode, string, double, double>? dragSignal = null, Action<SceneNode, string>? mouseButtonSignal = null, Action<SceneNode, string, bool>? textFocusSignal = null)
    {
        var width = double.IsFinite(viewportWidth) && viewportWidth > 0 ? viewportWidth : 1280;
        var height = double.IsFinite(viewportHeight) && viewportHeight > 0 ? viewportHeight : 800;
        foreach (var surfaceGui in GameProjectStore.Flatten(project.Workspace.Children).Where(node => node.Type == "SurfaceGui" && node.Enabled))
        {
            if (ResolveWorldGuiAdornee(project, surfaceGui) is not { } adornee || !TryGetSurfaceFrame(adornee, surfaceGui.Face, out var frame)) continue;
            var pixelsPerStud = Math.Clamp(surfaceGui.PixelsPerStud, 1, 1000);
            var canvasSize = surfaceGui.SurfaceGuiSizingMode == "FixedSize"
                ? surfaceGui.SurfaceGuiCanvasSize
                : [frame.Width * pixelsPerStud, frame.Height * pixelsPerStud];
            var guiWidth = Math.Clamp(canvasSize.ElementAtOrDefault(0), 1, 4000);
            var guiHeight = Math.Clamp(canvasSize.ElementAtOrDefault(1), 1, 4000);
            var element = new Canvas
            {
                Tag = surfaceGui,
                Width = guiWidth,
                Height = guiHeight,
                Background = Brushes.Transparent,
                ClipToBounds = surfaceGui.ClipsDescendants,
                IsHitTestVisible = isInteractive,
                RenderTransformOrigin = new Point(.5, .5)
            };
            AddChildren(element, surfaceGui, project, guiWidth, guiHeight, selectedId, activated, textChanged, propertyChanged, dragSignal, mouseButtonSignal, textFocusSignal);
            Panel.SetZIndex(element, SurfaceGuiRenderLayer(surfaceGui));
            canvas.Children.Add(element);
        }
        UpdateSurfaceGuiPositions(canvas, project, cameraPosition, lookDirection, upDirection, fieldOfView, width, height);
    }

    public static void UpdateSurfaceGuiPositions(Canvas canvas, GameProject project, Vector3 cameraPosition, Vector3 lookDirection,
        Vector3 upDirection, float fieldOfView, double viewportWidth, double viewportHeight)
    {
        var width = double.IsFinite(viewportWidth) && viewportWidth > 0 ? viewportWidth : 1280;
        var height = double.IsFinite(viewportHeight) && viewportHeight > 0 ? viewportHeight : 800;
        foreach (var visual in canvas.Children.OfType<Canvas>().Where(item => item.Tag is SceneNode { Type: "SurfaceGui" }))
        {
            var surfaceGui = (SceneNode)visual.Tag;
            Panel.SetZIndex(visual, SurfaceGuiRenderLayer(surfaceGui));
            var adornee = ResolveWorldGuiAdornee(project, surfaceGui);
            if (!surfaceGui.Enabled || adornee is null || !TryGetSurfaceFrame(adornee, surfaceGui.Face, out var frame))
            {
                visual.Visibility = Visibility.Collapsed;
                continue;
            }
            var surfaceCenter = frame.Center;
            if (!TryProjectBillboard([surfaceCenter.X, surfaceCenter.Y, surfaceCenter.Z], cameraPosition, lookDirection,
                    upDirection, fieldOfView, width, height, out var screenX, out var screenY, out var distance)
                || surfaceGui.MaxDistance > 0 && distance > surfaceGui.MaxDistance
                || Vector3.Dot(frame.Normal, cameraPosition - surfaceCenter) <= 0
                || !surfaceGui.AlwaysOnTop && IsWorldGuiOccluded(project, adornee, surfaceCenter, cameraPosition))
            {
                visual.Visibility = Visibility.Collapsed;
                continue;
            }
            if (!TryProjectBillboard([surfaceCenter.X + frame.Right.X * frame.Width, surfaceCenter.Y + frame.Right.Y * frame.Width, surfaceCenter.Z + frame.Right.Z * frame.Width],
                    cameraPosition, lookDirection, upDirection, fieldOfView, width, height, out var rightX, out var rightY, out _)
                || !TryProjectBillboard([surfaceCenter.X + frame.Up.X * frame.Height, surfaceCenter.Y + frame.Up.Y * frame.Height, surfaceCenter.Z + frame.Up.Z * frame.Height],
                    cameraPosition, lookDirection, upDirection, fieldOfView, width, height, out var upX, out var upY, out _))
            {
                visual.Visibility = Visibility.Collapsed;
                continue;
            }
            var projectedWidth = Math.Sqrt(Math.Pow(rightX - screenX, 2) + Math.Pow(rightY - screenY, 2)) * 2;
            var projectedHeight = Math.Sqrt(Math.Pow(upX - screenX, 2) + Math.Pow(upY - screenY, 2)) * 2;
            if (!double.IsFinite(projectedWidth) || !double.IsFinite(projectedHeight) || projectedWidth < .5 || projectedHeight < .5)
            {
                visual.Visibility = Visibility.Collapsed;
                continue;
            }
            var rotation = Math.Atan2(rightY - screenY, rightX - screenX) * 180 / Math.PI;
            visual.RenderTransform = new TransformGroup
            {
                Children =
                [
                    new ScaleTransform(projectedWidth / visual.Width, projectedHeight / visual.Height),
                    new RotateTransform(rotation)
                ]
            };
            visual.Visibility = Visibility.Visible;
            Canvas.SetLeft(visual, screenX - visual.Width / 2);
            Canvas.SetTop(visual, screenY - visual.Height / 2);
        }
    }

    private static int SurfaceGuiRenderLayer(SceneNode surfaceGui)
    {
        var offset = (int)Math.Clamp(Math.Round(surfaceGui.SurfaceGuiZOffset), -10000, 10000);
        return surfaceGui.AlwaysOnTop ? int.MaxValue - 10000 + offset : int.MinValue + 10000 + offset;
    }

    private static SceneNode? ResolveWorldGuiAdornee(GameProject project, SceneNode gui)
    {
        var nodes = GameProjectStore.Flatten(project.Workspace.Children);
        if (!string.IsNullOrEmpty(gui.Adornee)) return nodes.FirstOrDefault(node => node.Id == gui.Adornee && SceneNodeTypes.IsBasePart(node));
        return nodes.FirstOrDefault(node => node.Children.Any(child => child.Id == gui.Id) && SceneNodeTypes.IsBasePart(node));
    }

    private static bool TryGetSurfaceFrame(SceneNode adornee, string face, out (Vector3 Center, Vector3 Right, Vector3 Up, Vector3 Normal, float Width, float Height) frame)
    {
        var local = face switch
        {
            "Back" => (Right: -Vector3.UnitX, Up: Vector3.UnitY, Normal: Vector3.UnitZ),
            "Left" => (Right: Vector3.UnitZ, Up: Vector3.UnitY, Normal: -Vector3.UnitX),
            "Right" => (Right: -Vector3.UnitZ, Up: Vector3.UnitY, Normal: Vector3.UnitX),
            "Top" => (Right: Vector3.UnitX, Up: -Vector3.UnitZ, Normal: Vector3.UnitY),
            "Bottom" => (Right: Vector3.UnitX, Up: Vector3.UnitZ, Normal: -Vector3.UnitY),
            _ => (Right: Vector3.UnitX, Up: Vector3.UnitY, Normal: -Vector3.UnitZ)
        };
        var radians = new Vector3(adornee.Rotation[0], adornee.Rotation[1], adornee.Rotation[2]) * (MathF.PI / 180);
        var rotation = System.Numerics.Matrix4x4.CreateRotationZ(radians.Z) * System.Numerics.Matrix4x4.CreateRotationX(radians.X) * System.Numerics.Matrix4x4.CreateRotationY(radians.Y);
        var right = Vector3.Normalize(Vector3.TransformNormal(local.Right, rotation));
        var up = Vector3.Normalize(Vector3.TransformNormal(local.Up, rotation));
        var normal = Vector3.Normalize(Vector3.TransformNormal(local.Normal, rotation));
        var size = new Vector3(Math.Abs(adornee.Size[0]), Math.Abs(adornee.Size[1]), Math.Abs(adornee.Size[2]));
        var halfDepth = (Math.Abs(local.Normal.X) * size.X + Math.Abs(local.Normal.Y) * size.Y + Math.Abs(local.Normal.Z) * size.Z) * .5f;
        var faceWidth = Math.Abs(local.Right.X) * size.X + Math.Abs(local.Right.Y) * size.Y + Math.Abs(local.Right.Z) * size.Z;
        var faceHeight = Math.Abs(local.Up.X) * size.X + Math.Abs(local.Up.Y) * size.Y + Math.Abs(local.Up.Z) * size.Z;
        var center = new Vector3(adornee.Position[0], adornee.Position[1], adornee.Position[2]) + normal * halfDepth;
        frame = (center, right, up, normal, faceWidth, faceHeight);
        return faceWidth > 0 && faceHeight > 0;
    }

    private static SceneNode? ResolveBillboardAdornee(GameProject project, SceneNode billboard)
    {
        var nodes = GameProjectStore.Flatten(project.Workspace.Children);
        if (billboard.Adornee.Length > 0)
            return nodes.FirstOrDefault(node => node.Id == billboard.Adornee && (SceneNodeTypes.IsBasePart(node) || node.Type == "Attachment") && (node.Type != "Attachment" || nodes.Any(parent => parent.Children.Any(child => child.Id == node.Id) && SceneNodeTypes.IsBasePart(parent))));
        return nodes.FirstOrDefault(node => node.Children.Any(child => child.Id == billboard.Id) && SceneNodeTypes.IsBasePart(node));
    }

    private static float[]? BillboardPosition(GameProject project, SceneNode adornee)
    {
        if (adornee.Type != "Attachment") return adornee.Position;
        var parent=GameProjectStore.Flatten(project.Workspace.Children).FirstOrDefault(node=>node.Children.Any(child=>child.Id==adornee.Id));
        if (parent is null || !SceneNodeTypes.IsBasePart(parent)) return null;
        return LocalAttachmentWorldGeometry.Resolve(parent.Position,parent.Rotation,adornee.Position);
    }

    private static bool TryProjectBillboard(float[] position, Vector3 cameraPosition, Vector3 lookDirection, Vector3 upDirection,
        float fieldOfView, double viewportWidth, double viewportHeight, out double screenX, out double screenY, out float distance)
    {
        screenX = screenY = 0;
        distance = 0;
        if (position.Length < 3 || viewportWidth <= 0 || viewportHeight <= 0 || lookDirection.LengthSquared() < .000001f) return false;
        var look = Vector3.Normalize(lookDirection);
        var right = Vector3.Cross(look, upDirection);
        if (right.LengthSquared() < .000001f) return false;
        right = Vector3.Normalize(right);
        var screenUp = Vector3.Normalize(Vector3.Cross(right, look));
        var relative = new Vector3(position[0], position[1], position[2]) - cameraPosition;
        distance = relative.Length();
        var depth = Vector3.Dot(relative, look);
        if (depth <= .01f || !float.IsFinite(depth)) return false;
        var tangent = Math.Tan(Math.Clamp(fieldOfView, 1, 179) * Math.PI / 360);
        var aspect = viewportWidth / viewportHeight;
        var horizontal = Vector3.Dot(relative, right) / ((double)depth * tangent * aspect);
        var vertical = Vector3.Dot(relative, screenUp) / ((double)depth * tangent);
        screenX = viewportWidth * (.5 + horizontal * .5);
        screenY = viewportHeight * (.5 - vertical * .5);
        return double.IsFinite(screenX) && double.IsFinite(screenY);
    }

    private static float[] ApplyBillboardOffset(float[] origin, float[] offset, float[] worldOffset, Vector3 lookDirection, Vector3 upDirection)
    {
        if (origin.Length < 3 || offset.Length < 3 || worldOffset.Length < 3 || lookDirection.LengthSquared() < .000001f) return origin;
        var look = Vector3.Normalize(lookDirection);
        var right = Vector3.Cross(look, upDirection);
        if (right.LengthSquared() < .000001f) return origin;
        right = Vector3.Normalize(right);
        var screenUp = Vector3.Normalize(Vector3.Cross(right, look));
        var displacement = new Vector3(worldOffset[0], worldOffset[1], worldOffset[2]) + right * offset[0] + screenUp * offset[1] + look * offset[2];
        return [origin[0] + displacement.X, origin[1] + displacement.Y, origin[2] + displacement.Z];
    }

    private static bool IsBillboardOccluded(GameProject project, SceneNode adornee, Vector3 cameraPosition)
    {
        return IsWorldGuiOccluded(project, adornee, new Vector3(adornee.Position[0], adornee.Position[1], adornee.Position[2]), cameraPosition);
    }

    private static bool IsWorldGuiOccluded(GameProject project, SceneNode adornee, Vector3 targetPosition, Vector3 cameraPosition)
    {
        var toTarget = targetPosition - cameraPosition;
        var maxDistance = toTarget.Length();
        if (maxDistance < .001f) return false;
        var ray = toTarget / maxDistance;
        var attachmentParentId = adornee.Type == "Attachment" ? GameProjectStore.Flatten(project.Workspace.Children).FirstOrDefault(node => node.Children.Any(child => child.Id == adornee.Id))?.Id : null;
        foreach (var part in GameProjectStore.Flatten(project.Workspace.Children).Where(SceneNodeTypes.IsBasePart))
        {
            if (part.Id == adornee.Id || part.Id == attachmentParentId || !part.CanQuery) continue;
            var hit = CollisionGeometry.Raycast(part, cameraPosition, ray * maxDistance);
            if (hit is { } rayHit && rayHit.Distance + .05f < maxDistance) return true;
        }
        return false;
    }

    private static void AddChildren(Canvas canvas, SceneNode parent, GameProject project, double availableWidth, double availableHeight, string? selectedId, Action<SceneNode>? activated, Action<SceneNode, string>? textChanged, Action<SceneNode, string>? propertyChanged, Action<SceneNode, string, double, double>? dragSignal, Action<SceneNode, string>? mouseButtonSignal, Action<SceneNode, string, bool>? textFocusSignal)
    {
        var padding = GetPadding(parent, availableWidth, availableHeight);
        var innerWidth = Math.Max(0, availableWidth - padding.Left - padding.Right);
        var innerHeight = Math.Max(0, availableHeight - padding.Top - padding.Bottom);
        var listLayout = parent.Children.FirstOrDefault(node => node.Type == "UIListLayout");
        var gridLayout = parent.Children.FirstOrDefault(node => node.Type == "UIGridLayout");
        var tableLayout = parent.Children.FirstOrDefault(node => node.Type == "UITableLayout");
        var pageLayout = parent.Children.FirstOrDefault(node => node.Type == "UIPageLayout");
        SceneNode[]? pageCandidates = null;
        var children = GetRenderableChildren(parent).ToArray();
        if ((gridLayout ?? listLayout)?.SortOrder == "Name")
            children = children.OrderBy(node => node.Name, StringComparer.Ordinal).ToArray();
        else if (listLayout is not null || gridLayout is not null || tableLayout is not null)
            children = children.OrderBy(node => node.LayoutOrder).ToArray();
        if(pageLayout is not null)
        {
            pageCandidates=LocalPageLayout.Pages(parent,pageLayout.SortOrder);
            var active=LocalPageLayout.NormalizeIndex(pageLayout.CurrentPageIndex,pageCandidates.Length,pageLayout.Circular);
            if(active>0)pageLayout.CurrentPageIndex=active;
            var outgoingPage=pageCandidates.FirstOrDefault(page=>page.Id==pageLayout.LocalPageTransitionFromId);
            var incomingPage=pageCandidates.FirstOrDefault(page=>page.Id==pageLayout.LocalPageTransitionToId);
            if(pageLayout.LocalPageTransitionActive && outgoingPage is not null && incomingPage is not null && !ReferenceEquals(outgoingPage,incomingPage))
                children=[outgoingPage,incomingPage];
            else children=active>0?[pageCandidates[active-1]]:[];
        }
        var grid = gridLayout is null ? default : GetGridMetrics(gridLayout, innerWidth, innerHeight, children.Length);
        var (gridColumns,gridRows)=gridLayout is null?(0,0):LocalGridPlacement.Dimensions(children.Length,grid.Capacity,gridLayout.FillDirection);
        var nominalGridWidth=gridColumns*grid.CellWidth+Math.Max(0,gridColumns-1)*grid.GapX;
        var nominalGridHeight=gridRows*grid.CellHeight+Math.Max(0,gridRows-1)*grid.GapY;
        var gridOriginX=gridLayout is null?0:AlignmentOffset(innerWidth,nominalGridWidth,gridLayout.HorizontalAlignment);
        var gridOriginY=gridLayout is null?0:AlignmentOffset(innerHeight,nominalGridHeight,gridLayout.VerticalAlignment);
        var wrappedList=listLayout is not null && UsesFlexListPlan(listLayout) && gridLayout is null?GetWrappedListLayout(children,listLayout,innerWidth,innerHeight):null;
        var listSizes = wrappedList?.Sizes ?? (listLayout is null ? [] : GetListSizes(children, listLayout, innerWidth, innerHeight));
        var listSpacing = listLayout is null ? 0 : GetListSpacing(listLayout, innerWidth, innerHeight);
        var listCrossSize = listLayout is null || listSizes.Length == 0 ? 0 :
            children.Select((node, index) => (listLayout.LayoutDirection == "Horizontal" ? listSizes[index].Height : listSizes[index].Width) * GetScale(node)).Max();
        var cursorX = padding.Left;
        var cursorY = padding.Top;
        if (listLayout is not null && children.Length > 0 && wrappedList is null)
        {
            if (listLayout.LayoutDirection == "Horizontal")
                cursorX += AlignmentOffset(innerWidth, children.Select((node, index) => listSizes[index].Width * GetScale(node)).Sum() + listSpacing * (children.Length - 1), listLayout.HorizontalAlignment);
            else
                cursorY += AlignmentOffset(innerHeight, children.Select((node, index) => listSizes[index].Height * GetScale(node)).Sum() + listSpacing * (children.Length - 1), listLayout.VerticalAlignment);
        }
        var tableColumns = tableLayout is null ? 1 : Math.Clamp(tableLayout.TableColumns, 1, 24);
        var tablePad = tableLayout is null ? (Horizontal:0d,Vertical:0d) : LocalTableLayoutGeometry.ResolvePadding(tableLayout.TablePaddingScale,tableLayout.TablePadding,innerWidth,innerHeight);
        var cellWidth = children.Length == 0 ? 0 : Math.Max(1, (innerWidth - tablePad.Horizontal * 2) / tableColumns);
        var tableRows = tableLayout is null ? new LocalTableLayoutGeometry.RowPlan([],[],0) : LocalTableLayoutGeometry.Rows(TableHeights(children,innerWidth,innerHeight,cellWidth,tableColumns,tableLayout), tableColumns, tableLayout.LayoutSpacing, tableLayout.TableMajorAxis);
        var occupiedGridWidth=0d;
        var occupiedGridHeight=0d;
        for (var index = 0; index < children.Length; index++)
        {
            var node = children[index];
            var elementSize = listLayout is null ? GetElementSize(node, innerWidth, innerHeight) : listSizes[index];
            double width = elementSize.Width;
            double height = elementSize.Height;
            var visualScale = GetScale(node);
            double left = padding.Left + node.PositionScale[0] * innerWidth + node.Position[0];
            double top = padding.Top + node.PositionScale[1] * innerHeight + node.Position[1];
            if (gridLayout is not null)
            {
                var (column,row)=LocalGridPlacement.Cell(index,children.Length,grid.Capacity,gridLayout.FillDirection,gridLayout.GridStartCorner);
                left = padding.Left + gridOriginX + column * (grid.CellWidth + grid.GapX);
                top = padding.Top + gridOriginY + row * (grid.CellHeight + grid.GapY);
                width = grid.CellWidth;
                height = grid.CellHeight;
            }
            else if(wrappedList is not null)
            {
                left=padding.Left+wrappedList.Positions[index].X;
                top=padding.Top+wrappedList.Positions[index].Y;
            }
            else if (listLayout is not null)
            {
                if (listLayout.LayoutDirection == "Horizontal")
                {
                    left = cursorX;
                    top = padding.Top;
                }
                else
                {
                    left = padding.Left;
                    top = cursorY;
                }
            }
            else if (tableLayout is not null)
            {
                var cell=LocalTableLayoutGeometry.Cell(index,children.Length,tableColumns,tableLayout.TableMajorAxis);
                left = padding.Left + tablePad.Horizontal + cell.Column * cellWidth;
                var row = cell.Row;
                top = padding.Top + tablePad.Vertical + tableRows.Offsets[row];
                width = cellWidth;
                var aspect = node.Children.FirstOrDefault(child => child.Type is "UIAspectRatio" or "UIAspectRatioConstraint");
                height = aspect is not null && aspect.AspectRatio > 0 ? width / aspect.AspectRatio : tableRows.Heights[row] / visualScale;
            }
            var constrained = listLayout is not null && gridLayout is null ? new Size(width, height) : ApplyLayoutConstraints(node, width, height, innerWidth, innerHeight);
            width = constrained.Width;
            height = constrained.Height;
            if (listLayout is not null && gridLayout is null && wrappedList is null)
            {
                if (listLayout.LayoutDirection == "Horizontal")
                {
                    var itemAlignment = GetItemLineAlignment(node,listLayout,listLayout.VerticalAlignment);
                    top += AlignmentOffset(innerHeight, listCrossSize, listLayout.VerticalAlignment)
                        + AlignmentOffset(listCrossSize, height * visualScale, itemAlignment);
                    cursorX += width * visualScale + listSpacing;
                }
                else
                {
                    var itemAlignment = GetItemLineAlignment(node,listLayout,listLayout.HorizontalAlignment);
                    left += AlignmentOffset(innerWidth, listCrossSize, listLayout.HorizontalAlignment)
                        + AlignmentOffset(listCrossSize, width * visualScale, itemAlignment);
                    cursorY += height * visualScale + listSpacing;
                }
            }
            if(gridLayout is not null)
            {
                occupiedGridWidth=Math.Max(occupiedGridWidth,left-padding.Left-gridOriginX+width*visualScale);
                occupiedGridHeight=Math.Max(occupiedGridHeight,top-padding.Top-gridOriginY+height*visualScale);
            }
            if(pageLayout is not null && pageLayout.LocalPageTransitionActive && pageCandidates is not null
                && pageLayout.LocalPageTransitionFromId is not null && pageLayout.LocalPageTransitionToId is not null)
            {
                var progress=LocalPageTransitionGeometry.Ease(Math.Clamp(pageLayout.LocalPageTransitionProgress,0,1),pageLayout.EasingStyle,pageLayout.EasingDirection);
                var direction=pageLayout.LocalPageTransitionDirection==0?1:pageLayout.LocalPageTransitionDirection;
                var outgoing=LocalPageTransitionGeometry.Offset(progress,direction,innerWidth,innerHeight,pageLayout.FillDirection=="Vertical",false);
                var incoming=LocalPageTransitionGeometry.Offset(progress,direction,innerWidth,innerHeight,pageLayout.FillDirection=="Vertical",true);
                if(node.Id==pageLayout.LocalPageTransitionFromId)
                {
                    left-=outgoing.X; top-=outgoing.Y;
                }
                else if(node.Id==pageLayout.LocalPageTransitionToId)
                {
                    left+=incoming.X; top+=incoming.Y;
                }
            }
            left -= Math.Clamp(node.AnchorPoint[0], 0, 1) * width * visualScale;
            top -= Math.Clamp(node.AnchorPoint[1], 0, 1) * height * visualScale;
            var visual = CreateNode(node, project, width, height, innerWidth, innerHeight, selectedId, activated, textChanged, propertyChanged, dragSignal, mouseButtonSignal, textFocusSignal);
            if (visual is null) continue;
            Canvas.SetLeft(visual, left);
            Canvas.SetTop(visual, top);
            Panel.SetZIndex(visual, node.ZIndex);
            canvas.Children.Add(visual);
        }
        AddLocalUiBlurBackdrops(canvas,parent,availableWidth,availableHeight);
        if(pageLayout is not null && children.Length>0)
            localRenderedPages.Add(canvas,new(pageLayout,parent,children[0]));
        if(gridLayout is not null)
        {
            var width=Math.Max(occupiedGridWidth,nominalGridWidth);
            var height=Math.Max(occupiedGridHeight,nominalGridHeight);
            localLayoutGeometry.Add(canvas,new(gridLayout,width,height,grid.CellWidth,grid.CellHeight,gridColumns,gridRows));
        }
        else if(wrappedList is not null && listLayout is not null)
            localLayoutGeometry.Add(canvas,new(listLayout,wrappedList.Content.Width,wrappedList.Content.Height,0,0,0,0));
        else if(listLayout is not null)
        {
            var horizontal=listLayout.LayoutDirection=="Horizontal";
            var main=children.Select((node,index)=>(horizontal?listSizes[index].Width:listSizes[index].Height)*GetScale(node)).Sum()
                +listSpacing*Math.Max(0,children.Length-1);
            localLayoutGeometry.Add(canvas,new(listLayout,horizontal?main:listCrossSize,horizontal?listCrossSize:main,0,0,0,0));
        }
    }

    private static void AddLocalUiBlurBackdrops(Canvas canvas,SceneNode parent,double parentWidth,double parentHeight)
    {
        if(!canvas.Children.OfType<FrameworkElement>().Any(visual=>visual.Tag is SceneNode node&&node.Children.Any(child=>child.Type=="UIBlur"&&child.Enabled)))return;
        var ordered=canvas.Children.OfType<FrameworkElement>().Where(visual=>visual.Tag is SceneNode)
            .OrderBy(Panel.GetZIndex).ToArray();
        bool Simple(FrameworkElement visual)=>visual.RenderTransform.Value.IsIdentity&&double.IsFinite(visual.Width)&&double.IsFinite(visual.Height)
            &&visual.Width>0&&visual.Height>0&&double.IsFinite(Canvas.GetLeft(visual))&&double.IsFinite(Canvas.GetTop(visual));
        Rect Bounds(FrameworkElement visual)=>new(Canvas.GetLeft(visual),Canvas.GetTop(visual),visual.Width,visual.Height);
        var added=0;
        for(var i=0;i<ordered.Length&&added<8;i++)
        {
            var target=ordered[i];var node=(SceneNode)target.Tag;
            if(node.Children.FirstOrDefault(child=>child.Type=="UIBlur"&&child.Enabled) is not {} blur||!Simple(target)
                ||node.Type is "CanvasGroup" or "UICanvasGroup"||node.Children.Any(child=>child.Type=="UIDragDetector")
                ||target.Width>2048||target.Height>2048||target.Width*target.Height>2000000)continue;
            var bounds=Bounds(target);var radius=LocalUiBlur.Radius(blur.UiBlurStrength);var halo=radius*2;
            var sample=new Rect(bounds.Left-halo,bounds.Top-halo,bounds.Width+2*halo,bounds.Height+2*halo);
            var sources=ordered.Take(i).Where(Simple).Where(source=>Bounds(source).IntersectsWith(sample)).ToArray();
            if(sources.Length>32)continue;
            var hasParent=IsRenderable(parent.Type)&&parent.BackgroundTransparency<1&&double.IsFinite(parentWidth)&&double.IsFinite(parentHeight)&&parentWidth>0&&parentHeight>0;
            if(sources.Length==0&&!hasParent)continue;
            var plate=new Canvas {Width=sample.Width,Height=sample.Height,IsHitTestVisible=false,ClipToBounds=true,Effect=new BlurEffect {Radius=radius,KernelType=KernelType.Gaussian}};
            void Place(FrameworkElement item,double x,double y)
            {
                Canvas.SetLeft(item,x-sample.Left);Canvas.SetTop(item,y-sample.Top);plate.Children.Add(item);
            }
            if(hasParent)Place(new Border {Width=parentWidth,Height=parentHeight,Background=BackgroundFor(parent),IsHitTestVisible=false},0,0);
            foreach(var source in sources)
            {
                var rect=Bounds(source);
                var brush=new VisualBrush(source) {ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,rect.Width,rect.Height),ViewportUnits=BrushMappingMode.RelativeToBoundingBox,Viewport=new Rect(0,0,1,1),Stretch=Stretch.Fill,TileMode=TileMode.None,AutoLayoutContent=false};
                Place(new Border {Width=rect.Width,Height=rect.Height,Background=brush,IsHitTestVisible=false},rect.Left,rect.Top);
            }
            var tintLayer=new Canvas {Width=sample.Width,Height=sample.Height,IsHitTestVisible=false};
            tintLayer.Children.Add(plate);
            var tint=ColorFrom(blur.Color,Colors.White);var tintTransparency=Math.Clamp(blur.Transparency,0,1);
            byte Channel(byte channel)=>(byte)Math.Round(channel+(255-channel)*tintTransparency);
            var effectiveTint=Color.FromRgb(Channel(tint.R),Channel(tint.G),Channel(tint.B));
            if(effectiveTint!=Colors.White)tintLayer.Effect=new LocalCanvasGroupTintEffect {Tint=effectiveTint};
            var clipper=new Canvas {Tag="LocalUIBlurBackdrop",Width=bounds.Width,Height=bounds.Height,IsHitTestVisible=false,ClipToBounds=true};
            if(node.Children.FirstOrDefault(child=>child.Type=="UICorner") is {} corner)
            {
                var radii=UICornerRadiusService.Render(corner,bounds.Width,bounds.Height);
                var clipRadius=Math.Min(Math.Min(radii.TopLeft,radii.TopRight),Math.Min(radii.BottomRight,radii.BottomLeft));
                clipper.Clip=new RectangleGeometry(new Rect(0,0,bounds.Width,bounds.Height),clipRadius,clipRadius);
            }
            Canvas.SetLeft(tintLayer,-halo);Canvas.SetTop(tintLayer,-halo);clipper.Children.Add(tintLayer);
            Canvas.SetLeft(clipper,bounds.Left);Canvas.SetTop(clipper,bounds.Top);Panel.SetZIndex(clipper,Panel.GetZIndex(target));
            canvas.Children.Insert(canvas.Children.IndexOf(target),clipper);added++;
        }
    }

    private static FrameworkElement? CreateNode(SceneNode node, GameProject project, double width, double height, double parentWidth, double parentHeight, string? selectedId, Action<SceneNode>? activated, Action<SceneNode, string>? textChanged, Action<SceneNode, string>? propertyChanged, Action<SceneNode, string, double, double>? dragSignal, Action<SceneNode, string>? mouseButtonSignal, Action<SceneNode, string, bool>? textFocusSignal)
    {
        var rounded = node.Children.FirstOrDefault(child => child.Type == "UICorner");
        var textNode = node.Type is "TextLabel" or "TextButton" or "TextBox";
        var outline = node.Children.FirstOrDefault(child => child.Enabled && child.Type=="UIOutline");
        var borderStrokes=node.Children.Where(child=>child.Enabled&&child.Type=="UIStroke"&&(!textNode||child.StrokeApplyMode=="Border"))
            .OrderBy(child=>child.ZIndex).ToArray();
        var textStrokes = node.Type is "TextLabel" or "TextButton" or "TextBox"
            ? node.Children.Where(child => child.Enabled && child.Type == "UIStroke" && child.StrokeApplyMode == "Contextual").ToArray()
            : [];
        if(LocalTextStrokeStyle.CreateRenderStroke(node) is { } legacyTextStroke)textStrokes=[legacyTextStroke,..textStrokes];
        var visualScale = GetScale(node);
        var strokeBaseColor = outline is null
            ? ColorFrom(node.BorderColor3, Colors.Black)
            : ColorFrom(outline.StrokeColor, Colors.White);
        Brush strokeBrush = outline is null ? BrushFrom(node.BorderColor3, Brushes.Black) : new SolidColorBrush(strokeBaseColor);
        var transform = new TransformGroup();
        transform.Children.Add(new ScaleTransform(visualScale, visualScale));
        transform.Children.Add(new RotateTransform(node.Rotation[2], width * visualScale * .5, height * visualScale * .5));
        var root = new Border
        {
            Tag = node,
            Width = width,
            Height = height,
            Background = Brushes.Transparent,
            BorderBrush = strokeBrush,
            BorderThickness = outline is null ? new Thickness(0) : new Thickness(LocalStrokeSizing.BorderThickness(outline,width,height)),
            CornerRadius = rounded is null ? new CornerRadius(0) : UICornerRadiusService.Render(rounded, width, height),
            ClipToBounds = rounded is not null || node.Type == "CanvasGroup",
            RenderTransform = transform
        };
        if(node.Type is "CanvasGroup" or "UICanvasGroup")
        {
            root.Opacity=1-Math.Clamp(node.GroupTransparency,0,1);
            var tint=ColorFrom(node.GroupColor3,Colors.White);
            if(tint.R!=255||tint.G!=255||tint.B!=255)
                root.Effect=new LocalCanvasGroupTintEffect { Tint=Color.FromRgb(tint.R,tint.G,tint.B) };
        }
        var content = new Grid();
        root.Child = content;
        var element = CreateVisual(node, project, width, height, activated, textChanged, propertyChanged, mouseButtonSignal, textFocusSignal, textStrokes);
        if(element is not null && parentSupportsTextShadow(node))ApplyGuiTypeface(element,node);
        var textShadows = node.Children.Where(child => child.Type == "UIShadow" && child.Enabled && child.ShadowMode == "Text")
            .OrderBy(child => child.ZIndex).ToArray();
        if (textShadows.Length > 0 && parentSupportsTextShadow(node))
        {
            content.Children.Add(new Border { Background = BackgroundFor(node), IsHitTestVisible = false });
            var textLayer = new Canvas { Width = width, Height = height, IsHitTestVisible = false };
            foreach (var shadow in textShadows)
                textLayer.Children.Add(CreateShadowVisual(node, shadow, width, height, rounded));
            if(node.Type=="TextBox"&&element is Grid textBoxElement&&textBoxElement.Children.OfType<TextBox>().FirstOrDefault() is {} input)
            {
                var shadowTexts=textLayer.Children.OfType<Grid>().SelectMany(grid=>grid.Children.OfType<TextBlock>()).ToArray();
                void SyncShadows(bool focused)
                {
                    foreach(var text in shadowTexts)
                    {
                        text.Text=input.Text;
                        if(!focused&&(node.GuiRichText||node.MaxVisibleGraphemes>=0))
                            ApplyRichRuns(text,GuiDisplayDocument(node,input.Text),false,node.TextTransparency,node.MaxVisibleGraphemes,node.TextScaled?text.FontSize/Math.Max(1,node.TextSize):1);
                        text.FlowDirection=NativeTextFlow(node.GuiTextDirection,text.Text);
                    }
                }
                input.TextChanged+=(_,_)=>SyncShadows(input.IsKeyboardFocusWithin);
                input.GotKeyboardFocus+=(_,_)=>SyncShadows(true);
                input.LostKeyboardFocus+=(_,_)=>SyncShadows(false);
                if(localTextBoxDisplayHooks.TryGetValue(input,out var hooks))hooks.UpdateShadows=()=>SyncShadows(input.IsKeyboardFocusWithin);
            }
            content.Children.Add(textLayer);
            if (element is TextBlock textBlock) textBlock.Background = Brushes.Transparent;
            else if (element is Control control) control.Background = Brushes.Transparent;
            else if (element is Grid textBoxGrid) textBoxGrid.Background = Brushes.Transparent;
        }
        if (element is not null) content.Children.Add(element);
        if(outline is null && borderStrokes.Length==0 && node.BackgroundTransparency<1 && node.BorderSizePixel>0)
        {
            var borderThickness=Math.Clamp(node.BorderSizePixel,0,64);
            var borderBox=LocalGuiBorderGeometry.Resolve(width,height,borderThickness,node.GuiBorderMode);
            var baseCorner=root.CornerRadius;
            var outside=-borderBox.X;
            var legacyBorder=new Border
            {
                Tag="LocalLegacyGuiBorder",
                Width=borderBox.Width,
                Height=borderBox.Height,
                BorderThickness=new Thickness(borderThickness),
                BorderBrush=new SolidColorBrush(WithTransparency(ColorFrom(node.BorderColor3,Colors.Black),node.BackgroundTransparency)),
                CornerRadius=rounded is null?new CornerRadius(0):new CornerRadius(baseCorner.TopLeft+outside,baseCorner.TopRight+outside,baseCorner.BottomRight+outside,baseCorner.BottomLeft+outside),
                IsHitTestVisible=false
            };
            var borderLayer=new Canvas {IsHitTestVisible=false,ClipToBounds=false};
            Canvas.SetLeft(legacyBorder,borderBox.X);
            Canvas.SetTop(legacyBorder,borderBox.Y);
            borderLayer.Children.Add(legacyBorder);
            content.Children.Add(borderLayer);
        }
        var childCanvas = new Canvas { ClipToBounds = node.Type == "ScrollingFrame" || node.ClipsDescendants };
        var requestedCanvasWidth = node.CanvasSizeScale[0] * width + node.CanvasSize[0];
        var requestedCanvasHeight = node.CanvasSizeScale[1] * height + node.CanvasSize[1];
        childCanvas.Width = Math.Max(width, requestedCanvasWidth);
        childCanvas.Height = Math.Max(height, requestedCanvasHeight);
        var childLayoutWidth=width;var childLayoutHeight=height;
        if (node.Type == "ScrollingFrame")
        {
            var canScrollHorizontally = node.ScrollingEnabled && node.ScrollingDirection is ("X" or "XY");
            var canScrollVertically = node.ScrollingEnabled && node.ScrollingDirection is ("Y" or "XY");
            var estimatedWidth=childCanvas.Width;var estimatedHeight=childCanvas.Height;
            if(node.AutomaticCanvasSize!="None")
            {
                var estimated=GetChildrenExtent(node,width,height);
                if(node.AutomaticCanvasSize is "X" or "XY")estimatedWidth=Math.Max(estimatedWidth,estimated.Width);
                if(node.AutomaticCanvasSize is "Y" or "XY")estimatedHeight=Math.Max(estimatedHeight,estimated.Height);
            }
            var inset=LocalScrollInset.Resolve(width,height,requestedCanvasWidth,requestedCanvasHeight,node.ScrollBarThickness,node.VerticalScrollBarInset,node.HorizontalScrollBarInset,
                canScrollVertically&&estimatedHeight>height+.01,canScrollHorizontally&&estimatedWidth>width+.01);
            childLayoutWidth=inset.WindowWidth;childLayoutHeight=inset.WindowHeight;
            childCanvas.Width=inset.CanvasWidth;childCanvas.Height=inset.CanvasHeight;
            var scroll = new ScrollViewer
            {
                Tag = node,
                CanContentScroll = false,
                Content = childCanvas,
                HorizontalScrollBarVisibility = canScrollHorizontally ? ScrollBarVisibility.Auto : ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility = canScrollVertically ? ScrollBarVisibility.Auto : ScrollBarVisibility.Hidden,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0)
            };
            scroll.Template=LocalScrollInsetViewerTemplate();
            var scrollBarStyle = new Style(typeof(ScrollBar));
            var thickness=(double)Math.Clamp(node.ScrollBarThickness,0,100);
            var transparency=float.IsFinite(node.ScrollBarImageTransparency)?Math.Clamp(node.ScrollBarImageTransparency,0,1):0;
            scrollBarStyle.Setters.Add(new Setter(UIElement.OpacityProperty,1d-transparency));
            var tint=ColorFrom(node.ScrollBarImageColor3,Colors.White);
            if(tint!=Colors.White)
            {
                scrollBarStyle.Setters.Add(new Setter(Control.TemplateProperty,LocalTintedScrollBarTemplate()));
                scrollBarStyle.Setters.Add(new Setter(FrameworkElement.TagProperty,new SolidColorBrush(tint)));
            }
            var vertical=new Trigger {Property=ScrollBar.OrientationProperty,Value=Orientation.Vertical};
            vertical.Setters.Add(new Setter(FrameworkElement.WidthProperty,thickness));
            vertical.Setters.Add(new Setter(FrameworkElement.HeightProperty,double.NaN));
            var horizontal=new Trigger {Property=ScrollBar.OrientationProperty,Value=Orientation.Horizontal};
            horizontal.Setters.Add(new Setter(FrameworkElement.WidthProperty,double.NaN));
            horizontal.Setters.Add(new Setter(FrameworkElement.HeightProperty,thickness));
            scrollBarStyle.Triggers.Add(vertical);
            scrollBarStyle.Triggers.Add(horizontal);
            scroll.Resources[typeof(ScrollBar)] = scrollBarStyle;
            scroll.PreviewMouseWheel += (_, args) =>
            {
                if (!node.ScrollingEnabled)
                {
                    args.Handled = true;
                    return;
                }
                if (node.ScrollingDirection == "X")
                {
                    scroll.ScrollToHorizontalOffset(scroll.HorizontalOffset - args.Delta);
                    args.Handled = true;
                }
            };
            void ApplyCanvasPosition()
            {
                scroll.ScrollToHorizontalOffset(canScrollHorizontally ? Math.Clamp(node.CanvasPosition[0], 0, Math.Max(0, childCanvas.Width - (scroll.ViewportWidth>0?scroll.ViewportWidth:childLayoutWidth))) : 0);
                scroll.ScrollToVerticalOffset(canScrollVertically ? Math.Clamp(node.CanvasPosition[1], 0, Math.Max(0, childCanvas.Height - (scroll.ViewportHeight>0?scroll.ViewportHeight:childLayoutHeight))) : 0);
            }
            ApplyCanvasPosition();
            scroll.Loaded += (_, _) => ApplyCanvasPosition();
            scroll.ScrollChanged += (_, _) =>
            {
                var next = new[]
                {
                    canScrollHorizontally ? (float)scroll.HorizontalOffset : 0,
                    canScrollVertically ? (float)scroll.VerticalOffset : 0
                };
                if (node.CanvasPosition.SequenceEqual(next)) return;
                node.CanvasPosition = next;
                propertyChanged?.Invoke(node, "CanvasPosition");
            };
            content.Children.Add(scroll);
        }
        else content.Children.Add(childCanvas);
        AddChildren(childCanvas, node, project, childLayoutWidth, childLayoutHeight, selectedId, activated, textChanged, propertyChanged, dragSignal, mouseButtonSignal, textFocusSignal);
        if (node.Type == "ScrollingFrame" && node.AutomaticCanvasSize != "None")
        {
            var contentWidth = childCanvas.Children.OfType<FrameworkElement>().Where(child=>!Equals(child.Tag,"LocalUIBlurBackdrop"))
                .Select(child => Canvas.GetLeft(child) + (double.IsFinite(child.Width) ? child.Width : child.ActualWidth))
                .Where(double.IsFinite).DefaultIfEmpty(childLayoutWidth).Max();
            var contentHeight = childCanvas.Children.OfType<FrameworkElement>().Where(child=>!Equals(child.Tag,"LocalUIBlurBackdrop"))
                .Select(child => Canvas.GetTop(child) + (double.IsFinite(child.Height) ? child.Height : child.ActualHeight))
                .Where(double.IsFinite).DefaultIfEmpty(childLayoutHeight).Max();
            if (node.AutomaticCanvasSize is "X" or "XY") childCanvas.Width = Math.Max(childCanvas.Width, contentWidth);
            if (node.AutomaticCanvasSize is "Y" or "XY") childCanvas.Height = Math.Max(childCanvas.Height, contentHeight);
        }
        foreach (var shadow in node.Children.Where(child => child.Type == "UIShadow" && child.Enabled && child.ShadowInset && child.ShadowMode == "Shape").OrderBy(child => child.ZIndex))
        {
            var insetLayer = new Canvas { Width = width, Height = height, ClipToBounds = true, IsHitTestVisible = false };
            insetLayer.Children.Add(CreateShadowVisual(node, shadow, width, height, rounded));
            content.Children.Add(insetLayer);
        }
        if (node.Id == selectedId || node.Children.Any(child => child.Id == selectedId && Components.Contains(child.Type)))
            content.Children.Add(new Border { BorderBrush = new SolidColorBrush(Color.FromRgb(74, 163, 255)), BorderThickness = new Thickness(2), IsHitTestVisible = false });
        var outerShadows = node.Children.Where(child => child.Type == "UIShadow" && child.Enabled && child.ShadowMode == "Shape" && !child.ShadowInset)
            .OrderBy(child => child.ZIndex).ToArray();
        if (outerShadows.Length == 0 && borderStrokes.Length==0)
        {
            AttachDragBehavior(root, node, parentWidth, parentHeight, propertyChanged, dragSignal);
            return root;
        }
        var layer = new Canvas { Tag = node, Width = width, Height = height, RenderTransform = transform };
        root.RenderTransform = null;
        foreach (var shadow in outerShadows)
            layer.Children.Add(CreateShadowVisual(node, shadow, width, height, rounded));
        if(borderStrokes.Length==0)layer.Children.Add(root);
        else
        {
            var body=new Canvas {Width=width,Height=height,ClipToBounds=false,Opacity=root.Opacity,Effect=root.Effect};
            root.Opacity=1;root.Effect=null;
            body.Children.Add(root);
            var strokeLayer=new Canvas {Width=width,Height=height,ClipToBounds=false,IsHitTestVisible=false};
            foreach(var stroke in borderStrokes)
            {
                if(LocalStrokeBorderGeometry.Resolve(stroke,width,height) is not {} bounds)continue;
                var expansion=-bounds.X;
                var shortest=Math.Min(bounds.Width,bounds.Height)/2;
                double Radius(double value)=>rounded is null?0:Math.Clamp(value+expansion,0,shortest);
                var color=WithTransparency(ColorFrom(stroke.StrokeColor,Colors.White),stroke.Transparency);
                var gradient=stroke.Children.FirstOrDefault(child=>child.Type=="UIGradient"&&child.Enabled);
                var overlay=new Border
                {
                    Tag="LocalUIStrokeBorder",Width=bounds.Width,Height=bounds.Height,
                    BorderThickness=new Thickness(bounds.Thickness),BorderBrush=gradient is null?new SolidColorBrush(color):GradientBrush(gradient,color),
                    CornerRadius=new CornerRadius(Radius(root.CornerRadius.TopLeft),Radius(root.CornerRadius.TopRight),Radius(root.CornerRadius.BottomRight),Radius(root.CornerRadius.BottomLeft)),
                    IsHitTestVisible=false
                };
                Canvas.SetLeft(overlay,bounds.X);Canvas.SetTop(overlay,bounds.Y);
                strokeLayer.Children.Add(overlay);
            }
            body.Children.Add(strokeLayer);layer.Children.Add(body);
        }
        AttachDragBehavior(layer, node, parentWidth, parentHeight, propertyChanged, dragSignal);
        return layer;
    }

    private static void AttachDragBehavior(FrameworkElement visual, SceneNode node, double parentWidth, double parentHeight, Action<SceneNode, string>? propertyChanged, Action<SceneNode, string, double, double>? dragSignal)
    {
        var detectors = node.Children.Where(child => child.Type == "UIDragDetector").ToArray();
        if (propertyChanged is null || detectors.Length == 0) return;
        var dragging = false;
        SceneNode? activeDetector = null;
        var pointerStart = new Point();
        var lastPointer = new Point();
        TouchDevice? activeTouchDevice=null;
        var leftStart = 0d;
        var topStart = 0d;
        var startPosition=node.Position.ToArray();
        var startPositionScale=node.PositionScale.ToArray();
        float[] startDragScale=[0,0],startDragOffset=[0,0];
        bool BeginDrag(Point pointer, Func<bool> capture,TouchDevice? touchDevice=null)
        {
            if (dragging) return false;
            activeDetector = detectors.FirstOrDefault(detector => detector.Enabled);
            if (activeDetector is null) return false;
            pointerStart = lastPointer = pointer;
            activeTouchDevice=touchDevice;
            leftStart = Canvas.GetLeft(visual);
            topStart = Canvas.GetTop(visual);
            if (!double.IsFinite(leftStart)) leftStart = 0;
            if (!double.IsFinite(topStart)) topStart = 0;
            startPosition=node.Position.ToArray();
            startPositionScale=node.PositionScale.ToArray();
            startDragScale=activeDetector.GuiDragTranslationScale.ToArray();
            startDragOffset=activeDetector.GuiDragTranslationOffset.ToArray();
            dragging = capture();
            if (!dragging)
            {
                activeDetector = null;
                activeTouchDevice=null;
                return false;
            }
            dragSignal?.Invoke(activeDetector, "DragStart", pointer.X, pointer.Y);
            return true;
        }
        void UpdateDrag(Point pointer, Action releaseCapture)
        {
            if (!dragging) return;
            lastPointer=pointer;
            if (activeDetector is null || !activeDetector.Enabled || !node.Children.Contains(activeDetector))
            {
                EndDrag(pointer,releaseCapture);
                return;
            }
            var (deltaX,deltaY)=LocalGuiDragProjection.Project(activeDetector.GuiDragStyle,activeDetector.GuiDragAxis,node.Rotation[2],
                pointer.X-pointerStart.X,pointer.Y-pointerStart.Y);
            ApplyLocalGuiDragResponse(visual,node,activeDetector,leftStart,topStart,startPositionScale,startPosition,
                startDragScale,startDragOffset,deltaX,deltaY,parentWidth,parentHeight,propertyChanged);
            dragSignal?.Invoke(activeDetector, "DragContinue", pointer.X, pointer.Y);
        }
        void EndDrag(Point pointer, Action releaseCapture)
        {
            if (!dragging) return;
            dragging = false;
            var detector=activeDetector;
            activeDetector=null;
            activeTouchDevice=null;
            if(detector is not null)dragSignal?.Invoke(detector,"DragEnd",pointer.X,pointer.Y);
            releaseCapture();
        }
        visual.MouseLeftButtonDown += (_, args) =>
        {
            if (dragging || ParentCanvas(visual) is not { } canvas) return;
            if (BeginDrag(args.GetPosition(canvas), visual.CaptureMouse)) args.Handled = true;
        };
        visual.MouseMove += (_, args) =>
        {
            if (!dragging || activeTouchDevice is not null || ParentCanvas(visual) is not { } canvas) return;
            UpdateDrag(args.GetPosition(canvas), visual.ReleaseMouseCapture);
            args.Handled = true;
        };
        visual.MouseLeftButtonUp += (_, args) =>
        {
            if (!dragging || activeTouchDevice is not null) return;
            var position = ParentCanvas(visual) is { } canvas ? args.GetPosition(canvas) : new Point();
            EndDrag(position, visual.ReleaseMouseCapture);
            args.Handled = true;
        };
        visual.TouchDown += (_, args) =>
        {
            if (dragging || ParentCanvas(visual) is not { } canvas) return;
            if (BeginDrag(args.GetTouchPoint(canvas).Position, () => visual.CaptureTouch(args.TouchDevice),args.TouchDevice)) args.Handled = true;
        };
        visual.TouchMove += (_, args) =>
        {
            if (!dragging || !ReferenceEquals(activeTouchDevice,args.TouchDevice) || ParentCanvas(visual) is not { } canvas) return;
            UpdateDrag(args.GetTouchPoint(canvas).Position, () => visual.ReleaseTouchCapture(args.TouchDevice));
            args.Handled = true;
        };
        visual.TouchUp += (_, args) =>
        {
            if (!dragging || !ReferenceEquals(activeTouchDevice,args.TouchDevice) || ParentCanvas(visual) is not { } canvas) return;
            EndDrag(args.GetTouchPoint(canvas).Position, () => visual.ReleaseTouchCapture(args.TouchDevice));
            args.Handled = true;
        };
        visual.LostMouseCapture+=(_,args) =>
        {
            if(dragging&&activeTouchDevice is null&&ReferenceEquals(args.OriginalSource,visual))EndDrag(lastPointer,()=>{});
        };
        visual.LostTouchCapture+=(_,args) =>
        {
            if(dragging&&ReferenceEquals(activeTouchDevice,args.TouchDevice)&&ReferenceEquals(args.OriginalSource,visual))EndDrag(lastPointer,()=>{});
        };
    }

    public static void ApplyLocalGuiDragResponse(FrameworkElement visual,SceneNode node,SceneNode detector,double leftStart,double topStart,
        float[] startPositionScale,float[] startPosition,float[] startDragScale,float[] startDragOffset,double deltaX,double deltaY,
        double parentWidth,double parentHeight,Action<SceneNode,string> propertyChanged)
    {
        var translation=LocalGuiDragResponse.TranslateBounded(detector,startDragScale,startDragOffset,deltaX,deltaY,parentWidth,parentHeight);
        if(translation.MovesParent)
        {
            if(!LocalGuiDragResponse.TryMoveParent(node,startPositionScale,startPosition,startDragScale,startDragOffset,translation.Scale,translation.Offset))return;
            Canvas.SetLeft(visual,leftStart+translation.PixelX);
            Canvas.SetTop(visual,topStart+translation.PixelY);
            propertyChanged(node,"Position");
        }
        if(!detector.GuiDragTranslationScale.SequenceEqual(translation.Scale)||!detector.GuiDragTranslationOffset.SequenceEqual(translation.Offset))
        {
            detector.GuiDragTranslationScale=translation.Scale;
            detector.GuiDragTranslationOffset=translation.Offset;
            propertyChanged(detector,"DragUDim2");
        }
    }

    private static Canvas? ParentCanvas(DependencyObject node)
    {
        for (var parent = VisualTreeHelper.GetParent(node); parent is not null; parent = VisualTreeHelper.GetParent(parent))
            if (parent is Canvas canvas) return canvas;
        return null;
    }

    private static TextAlignment TextHorizontal(SceneNode node)=>node.TextXAlignment switch
    {
        "Left"=>TextAlignment.Left,
        "Right"=>TextAlignment.Right,
        _=>TextAlignment.Center
    };

    private static VerticalAlignment TextVertical(SceneNode node)=>node.TextYAlignment switch
    {
        "Top"=>VerticalAlignment.Top,
        "Bottom"=>VerticalAlignment.Bottom,
        _=>VerticalAlignment.Center
    };
    private static FlowDirection NativeTextFlow(string direction,string text)=>LocalGuiTextDirection.IsRightToLeft(direction,text)
        ?FlowDirection.RightToLeft:FlowDirection.LeftToRight;

    private static TextDecorationCollection RichDecorations(LocalRichText.Style style)
    {
        var result=new TextDecorationCollection();
        if(style.Underline)result.Add(TextDecorations.Underline[0]);
        if(style.Strike)result.Add(TextDecorations.Strikethrough[0]);
        return result;
    }

    private static Brush RichForeground(string color,double transparency)
        =>new SolidColorBrush(WithTransparency(ColorFrom(color,Colors.White),(float)transparency));

    private static Brush RichOpacity(Brush brush,double? transparency)
    {
        if(transparency is not {} amount||amount==0)return brush;
        if(amount==1)return Brushes.Transparent;
        var adjusted=brush.CloneCurrentValue();adjusted.Opacity*=1-amount;
        return adjusted;
    }

    private static LocalRichText.Document GuiDisplayDocument(SceneNode node,string text)=>node.GuiRichText?LocalRichText.Parse(text):new(text,[new(text,new())]);

    private static void ApplyRichRuns(TextBlock block,LocalRichText.Document document,bool colors,double transparency,int limit=-1,double sizeScale=1,Brush? sourceForeground=null)
    {
        var visible=LocalVisibleGraphemes.VisibleLength(document.Text,limit);
        var position=0;
        block.Inlines.Clear();
        foreach(var segment in document.Segments)
        {
            void Add(string value,bool hidden)
            {
                if(value.Length==0)return;
                var run=new Run(value);
                if(segment.Style.NativeFamily is {} family)run.FontFamily=new FontFamily(family);
                if(segment.Style.EffectiveWeight is {} weight)run.FontWeight=FontWeight.FromOpenTypeWeight(weight);
                if(segment.Style.Size is {} size)run.FontSize=LocalRichText.RenderSize(size,sizeScale);
                if(segment.Style.EffectiveItalic)run.FontStyle=FontStyles.Italic;
                if(segment.Style.Underline||segment.Style.Strike)run.TextDecorations=RichDecorations(segment.Style);
                if(hidden)run.Foreground=Brushes.Transparent;
                else if(colors&&segment.Style.Color is { } color)run.Foreground=RichOpacity(RichForeground(color,transparency),segment.Style.Transparency);
                else if(segment.Style.Transparency is {} opacity)run.Foreground=RichOpacity(sourceForeground??block.Foreground,opacity);
                block.Inlines.Add(run);
            }
            var count=Math.Clamp(visible-position,0,segment.Text.Length);
            Add(segment.Text[..count],false);
            Add(segment.Text[count..],true);
            position+=segment.Text.Length;
        }
    }

    private static void ApplyGuiTypeface(FrameworkElement element,SceneNode node,bool richColors=true)
    {
        var face=node.GuiFontFace??new();
        if(!LocalTextFontMap.TryNativeFont(face,out var family,out var weight,out var italic))
            LocalTextFontMap.TryNativeFont(new(),out family,out weight,out italic);
        var typeface=new Typeface(new FontFamily(family),italic?FontStyles.Italic:FontStyles.Normal,FontWeight.FromOpenTypeWeight(weight),FontStretches.Normal);
        void Apply(FrameworkElement visual)
        {
            switch(visual)
            {
                case TextBlock text:
                    text.FontFamily=typeface.FontFamily;
                    text.FontWeight=typeface.Weight;
                    text.FontStyle=typeface.Style;
                    if(node.Type is ("TextLabel" or "TextButton") && (node.GuiRichText||node.MaxVisibleGraphemes>=0)
                        ||node.Type=="TextBox"&&(node.GuiRichText||node.MaxVisibleGraphemes>=0)&&Equals(text.Tag,"LocalTextBoxRich"))
                    {
                        var document=GuiDisplayDocument(node,node.Text);
                        ApplyRichRuns(text,document,richColors,node.TextTransparency,node.MaxVisibleGraphemes,node.TextScaled?text.FontSize/Math.Max(1,node.TextSize):1,richColors?ForegroundFor(node):text.Foreground);
                    }
                    else if(node.Type=="TextBox"&&Equals(text.Tag,"LocalTextBoxPlaceholder"))
                        ApplyRichRuns(text,new(node.PlaceholderText,[new(node.PlaceholderText,new())]),false,node.TextTransparency,node.MaxVisibleGraphemes);
                    text.FlowDirection=NativeTextFlow(node.GuiTextDirection,text.Text);
                    if(LocalLineHeightMultiplier(node)>1)
                    {
                        text.LineHeight=typeface.FontFamily.LineSpacing*text.FontSize*LocalLineHeightMultiplier(node);
                        text.LineStackingStrategy=LineStackingStrategy.BlockLineHeight;
                    }
                    break;
                case Control control:
                    control.FontFamily=typeface.FontFamily;
                    control.FontWeight=typeface.Weight;
                    control.FontStyle=typeface.Style;
                    if(control is TextBox input)input.FlowDirection=NativeTextFlow(node.GuiTextDirection,string.IsNullOrEmpty(input.Text)?node.PlaceholderText:input.Text);
                    if(control is ContentControl {Content:FrameworkElement contentChild})Apply(contentChild);
                    break;
                case StrokeTextVisual stroke:
                    stroke.SetTypeface(typeface);
                    stroke.SetTextDirection(node.GuiTextDirection);
                    if(node.GuiRichText && node.Type is ("TextLabel" or "TextButton" or "TextBox"))stroke.SetRichText(node.TextTransparency,node.TextScaled?Math.Max(1,node.TextSize):0);
                    if(node.Type is ("TextLabel" or "TextButton" or "TextBox"))stroke.SetVisibleGraphemes(node.MaxVisibleGraphemes);
                    break;
                case Panel panel:
                    foreach(var panelChild in panel.Children.OfType<FrameworkElement>())Apply(panelChild);
                    break;
                case Decorator {Child:FrameworkElement decoratedChild}:
                    Apply(decoratedChild);
                    break;
            }
        }
        Apply(element);
    }

    private static bool parentSupportsTextShadow(SceneNode node) => node.Type is "TextLabel" or "TextButton" or "TextBox";

    private static FrameworkElement CreateShadowVisual(SceneNode parent, SceneNode shadow, double width, double height, SceneNode? rounded)
    {
        var (offsetX, offsetY) = UIShadowService.ResolveOffset(shadow, width, height);
        var (spreadX, spreadY) = shadow.ShadowMode == "Text" ? (0d, 0d) : UIShadowService.ResolveSpread(shadow, width, height);
        var blur = UIShadowService.ResolveBlur(shadow, width, height);
        var color = WithTransparency(ColorFrom(shadow.Color, Colors.Black), shadow.Transparency);
        var gradient = shadow.Children.FirstOrDefault(child => child.Type == "UIGradient" && child.Enabled);
        Brush brush = gradient is null ? new SolidColorBrush(color) : GradientBrush(gradient, color);
        FrameworkElement visual;
        if (shadow.ShadowMode == "Text")
        {
            var fontSize = FontSizeFor(parent, width, height);
            var textLayer=new Grid { Width=width,Height=height,IsHitTestVisible=false };
            textLayer.Children.Add(new TextBlock
            {
                Text=parent.Text,
                Tag=parent.Type=="TextBox"?"LocalTextBoxRich":null,
                Foreground=brush,
                FontSize=fontSize,
                Margin=parent.Type=="TextBox"?new Thickness(5,4,5,4):parent.Type=="TextButton"?new Thickness(2):new Thickness(0),
                TextAlignment=TextHorizontal(parent),
                VerticalAlignment=TextVertical(parent),
                TextWrapping=parent.TextWrapped||parent.TextScaled?TextWrapping.Wrap:TextWrapping.NoWrap,
                TextTrimming=LocalTextTrimming(parent),
                IsHitTestVisible=false
            });
            visual=textLayer;
        }
        else
        {
            var shadowWidth = Math.Max(0, shadow.ShadowInset ? width : width + spreadX * 2);
            var shadowHeight = Math.Max(0, shadow.ShadowInset ? height : height + spreadY * 2);
            var radius = rounded is null ? new CornerRadius(0) : UICornerRadiusService.Render(rounded, shadowWidth, shadowHeight);
            visual = new Border
            {
                Width = shadowWidth,
                Height = shadowHeight,
                CornerRadius = radius,
                Background = !shadow.ShadowInset && shadow.ShadowShowBehindParent ? brush : Brushes.Transparent,
                BorderBrush = brush,
                BorderThickness = shadow.ShadowInset ? new Thickness(Math.Max(1, blur + Math.Max(spreadX, spreadY)))
                    : !shadow.ShadowShowBehindParent ? new Thickness(Math.Max(1, blur)) : new Thickness(0),
                IsHitTestVisible = false
            };
        }
        if(shadow.ShadowMode=="Text")ApplyGuiTypeface(visual,parent,false);
        if (blur > 0) visual.Effect = new BlurEffect { Radius = blur };
        Canvas.SetLeft(visual, offsetX - (shadow.ShadowInset ? 0 : spreadX));
        Canvas.SetTop(visual, offsetY - (shadow.ShadowInset ? 0 : spreadY));
        return visual;
    }

    private static FrameworkElement? CreateVisual(SceneNode node, GameProject project, double width, double height, Action<SceneNode>? activated, Action<SceneNode, string>? textChanged, Action<SceneNode, string>? propertyChanged, Action<SceneNode, string>? mouseButtonSignal, Action<SceneNode, string, bool>? textFocusSignal, IReadOnlyList<SceneNode> textStrokes)
    {
        var background = BackgroundFor(node);
        var fontSize = FontSizeFor(node, width, height);
        if(node.Type=="TextChannelWindow")
        {
            var data=node.LocalChatWindow??new LocalChatWindowData();
            var messages=new StackPanel{Margin=new Thickness(5)};
            var face=LocalChatWindowData.EffectiveFont(node);
            if(!LocalTextFontMap.TryNativeFont(face,out var family,out var weight,out var italic))
                LocalTextFontMap.TryNativeFont(new(),out family,out weight,out italic);
            foreach(var row in LocalChatWindowHistory.Rows(project,node))
                messages.Children.Add(new TextBlock{Text=LocalChatWindowData.DisplayText(row,data.ShowAvatars),Foreground=Brushes.White,
                    Background=new SolidColorBrush(Color.FromArgb(110,25,25,25)),Padding=new Thickness(4),Margin=new Thickness(0,2,0,2),
                    TextWrapping=TextWrapping.Wrap,FontSize=14,FontFamily=new FontFamily(family),FontWeight=FontWeight.FromOpenTypeWeight(weight),
                    FontStyle=italic?FontStyles.Italic:FontStyles.Normal});
            var scroll=new ScrollViewer{Content=messages,Background=background,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            scroll.Loaded+=(_,_)=>scroll.ScrollToEnd();
            return scroll;
        }
        if (node.Type == "TextBox")
        {
            var textStroke = textStrokes.Count > 0
                ? new StrokeTextVisual(node.Text, fontSize, Math.Max(1, width - 10), Math.Max(1, height - 8), node.TextWrapped || node.TextScaled, ForegroundFor(node), textStrokes, TextHorizontal(node), TextVertical(node))
                : null;
            var input = new TextBox
            {
                Tag = node,
                Text = node.Text,
                Foreground = ForegroundFor(node),
                Background = Brushes.Transparent,
                FontSize = fontSize,
                AcceptsReturn = node.MultiLine,
                IsReadOnly = textChanged is null || !node.TextEditable,
                TextWrapping = node.TextWrapped || node.TextScaled ? TextWrapping.Wrap : TextWrapping.NoWrap,
                TextAlignment = TextHorizontal(node),
                VerticalContentAlignment = TextVertical(node)
            };
            var placeholder = new TextBlock
            {
                Text = node.PlaceholderText,
                Tag="LocalTextBoxPlaceholder",
                Foreground = new SolidColorBrush(WithTransparency(ColorFrom(node.PlaceholderColor3,Colors.LightGray),node.TextTransparency)),
                FontSize=fontSize,
                Margin = new Thickness(5,4,5,4),
                TextAlignment = TextHorizontal(node),
                VerticalAlignment = TextVertical(node),
                TextWrapping = node.TextWrapped || node.TextScaled ? TextWrapping.Wrap : TextWrapping.NoWrap,
                IsHitTestVisible = false
            };
            placeholder.Visibility = string.IsNullOrEmpty(node.Text) && !string.IsNullOrEmpty(node.PlaceholderText) ? Visibility.Visible : Visibility.Collapsed;
            var richDisplay=textStroke is null?new TextBlock
            {
                Tag="LocalTextBoxRich",Text=node.Text,Foreground=ForegroundFor(node),FontSize=fontSize,
                Margin=new Thickness(5,4,5,4),TextAlignment=TextHorizontal(node),VerticalAlignment=TextVertical(node),
                TextWrapping=input.TextWrapping,IsHitTestVisible=false
            }:null;
            Grid? textBox=null;
            void UpdateRichDisplay(bool focused)
            {
                var displayActive=!focused&&(node.GuiRichText||node.MaxVisibleGraphemes>=0);
                input.Foreground=displayActive?Brushes.Transparent:ForegroundFor(node);
                if(textBox is not null)textBox.ClipToBounds=node.GuiRichText||node.MaxVisibleGraphemes>=0;
                if(textStroke is not null)
                {
                    textStroke.SetRichText(node.TextTransparency,node.TextScaled?Math.Max(1,node.TextSize):0,!focused&&node.GuiRichText);
                    textStroke.SetVisibleGraphemes(focused?-1:node.MaxVisibleGraphemes);
                }
                if(richDisplay is not null)
                {
                    richDisplay.Visibility=displayActive&&input.Text.Length>0?Visibility.Visible:Visibility.Collapsed;
                    if(displayActive)
                    {
                        ApplyRichRuns(richDisplay,GuiDisplayDocument(node,input.Text),true,node.TextTransparency,node.MaxVisibleGraphemes,node.TextScaled?richDisplay.FontSize/Math.Max(1,node.TextSize):1);
                        richDisplay.FlowDirection=NativeTextFlow(node.GuiTextDirection,richDisplay.Text);
                    }
                }
                ApplyRichRuns(placeholder,new(node.PlaceholderText,[new(node.PlaceholderText,new())]),false,node.TextTransparency,node.MaxVisibleGraphemes);
            }
            input.TextChanged += (_, _) =>
            {
                textStroke?.SetText(input.Text);
                input.FlowDirection=NativeTextFlow(node.GuiTextDirection,string.IsNullOrEmpty(input.Text)?node.PlaceholderText:input.Text);
                placeholder.Visibility = string.IsNullOrEmpty(input.Text) && !string.IsNullOrEmpty(node.PlaceholderText) ? Visibility.Visible : Visibility.Collapsed;
                UpdateRichDisplay(input.IsKeyboardFocusWithin);
                textChanged?.Invoke(node, input.Text);
            };
            var enterPressed = false;
            input.GotKeyboardFocus += (_, _) =>
            {
                UpdateRichDisplay(true);
                textFocusSignal?.Invoke(node, "Focused", false);
                if (textChanged is not null && node.TextEditable && node.ClearTextOnFocus && input.Text.Length > 0) input.Clear();
            };
            input.LostKeyboardFocus += (_, _) =>
            {
                UpdateRichDisplay(false);
                textFocusSignal?.Invoke(node, "FocusLost", enterPressed);
                enterPressed = false;
            };
            input.PreviewKeyDown += (_, args) =>
            {
                if (args.Key != Key.Enter || input.AcceptsReturn) return;
                enterPressed = true;
                args.Handled = true;
                Keyboard.ClearFocus();
            };
            textBox = new Grid { Background = background,ClipToBounds=node.GuiRichText||node.MaxVisibleGraphemes>=0 };
            if (textStroke is not null) textBox.Children.Add(textStroke);
            textBox.Children.Add(input);
            if(richDisplay is not null)textBox.Children.Add(richDisplay);
            textBox.Children.Add(placeholder);
            UpdateRichDisplay(false);
            localTextBoxDisplayHooks.Add(input,new(()=>UpdateRichDisplay(input.IsKeyboardFocusWithin)));
            return textBox;
        }
        if(node.Type=="TextLabel")
        {
            var label=new Grid { Background=background };
            label.Children.Add(textStrokes.Count>0
                ?new StrokeTextVisual(node.Text,fontSize,width,height,node.TextWrapped||node.TextScaled,ForegroundFor(node),textStrokes,TextHorizontal(node),TextVertical(node),LocalTextTrimming(node),LocalLineHeightMultiplier(node))
                :new TextBlock { Text=node.Text,Foreground=ForegroundFor(node),FontSize=fontSize,TextAlignment=TextHorizontal(node),
                    VerticalAlignment=TextVertical(node),TextWrapping=node.TextWrapped||node.TextScaled?TextWrapping.Wrap:TextWrapping.NoWrap,TextTrimming=LocalTextTrimming(node) });
            return label;
        }
        FrameworkElement? visual = node.Type switch
        {
            "Frame" or "CanvasGroup" or "UICanvasGroup" => new Border { Background = background },
            "ScrollingFrame" => new Border { Background = background },
            "ViewportFrame" => CreateViewportFrame(node, project),
            "VideoFrame" => CreateVideoFrame(node, project, background, propertyChanged),
            "ImageLabel" => CreateImageLabel(node, project, background),
            "ImageButton" => CreateImageButton(node, project, background),
            "TextButton" => new Button { Content = textStrokes.Count > 0
                ? new StrokeTextVisual(node.Text, fontSize, Math.Max(1, width - 4), Math.Max(1, height - 4), node.TextWrapped || node.TextScaled, ForegroundFor(node), textStrokes,TextHorizontal(node),TextVertical(node),LocalTextTrimming(node),LocalLineHeightMultiplier(node))
                : new TextBlock { Text = node.Text, FontSize = fontSize, TextWrapping = node.TextWrapped || node.TextScaled ? TextWrapping.Wrap : TextWrapping.NoWrap, TextAlignment = TextHorizontal(node), TextTrimming=LocalTextTrimming(node) },
                Foreground = ForegroundFor(node), Background = background, FontSize = fontSize, Padding = new Thickness(2),
                HorizontalContentAlignment=HorizontalAlignment.Stretch,VerticalContentAlignment=textStrokes.Count>0?VerticalAlignment.Center:TextVertical(node) },
            _ => null
        };
        if (visual is Button button)
        {
            button.IsEnabled = node.GuiInteractable;
            button.Template = CreateLocalButtonTemplate(node);
            if (activated is not null) button.Click += (_, _) => activated(node);
            if (mouseButtonSignal is not null)
            {
                button.PreviewMouseLeftButtonDown += (_, _) => mouseButtonSignal(node, "MouseButton1Down");
                button.PreviewMouseLeftButtonUp += (_, _) => mouseButtonSignal(node, "MouseButton1Up");
            }
        }
        return visual;
    }

    private static ControlTemplate CreateLocalButtonTemplate(SceneNode node)
    {
        Binding ParentBinding(string property)=>new(property) { RelativeSource=new RelativeSource(RelativeSourceMode.TemplatedParent) };
        var border=new FrameworkElementFactory(typeof(Border),"LocalButtonChrome");
        border.SetBinding(Border.BorderBrushProperty,ParentBinding("BorderBrush"));
        border.SetBinding(Border.BorderThicknessProperty,ParentBinding("BorderThickness"));
        border.SetBinding(Border.PaddingProperty,ParentBinding("Padding"));
        var imageButton=node.Type=="ImageButton";
        var auto=node.AutoButtonColor && (!imageButton || string.IsNullOrWhiteSpace(node.Asset));
        var background=new MultiBinding { Converter=new LocalButtonColorConverter(
            auto && (!imageButton || string.IsNullOrWhiteSpace(node.HoverImage)),
            auto && (!imageButton || string.IsNullOrWhiteSpace(node.PressedImage))) };
        foreach(var property in new[]{"Background","IsMouseOver","IsPressed","IsEnabled"}) background.Bindings.Add(ParentBinding(property));
        border.SetBinding(Border.BackgroundProperty,background);
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetBinding(ContentPresenter.ContentProperty,ParentBinding("Content"));
        presenter.SetBinding(ContentPresenter.ContentTemplateProperty,ParentBinding("ContentTemplate"));
        presenter.SetBinding(ContentPresenter.HorizontalAlignmentProperty,ParentBinding("HorizontalContentAlignment"));
        presenter.SetBinding(ContentPresenter.VerticalAlignmentProperty,ParentBinding("VerticalContentAlignment"));
        border.AppendChild(presenter);
        return new ControlTemplate(typeof(Button)) { VisualTree=border };
    }

    private sealed class LocalButtonColorConverter(bool hoverEnabled,bool pressEnabled):IMultiValueConverter
    {
        public object Convert(object[] values,Type targetType,object parameter,CultureInfo culture)
        {
            if(values.Length<4 || values[0] is not Brush brush) return Brushes.Transparent;
            if(values[3] is not true) return brush;
            var factor=values[2] is true ? (pressEnabled ? .72 : 1) : values[1] is true && hoverEnabled ? .88 : 1;
            if(factor==1) return brush;
            Color Shade(Color color)=>Color.FromArgb(color.A,(byte)Math.Round(color.R*factor),(byte)Math.Round(color.G*factor),(byte)Math.Round(color.B*factor));
            if(brush is SolidColorBrush solid)
            {
                var copy=solid.CloneCurrentValue();
                copy.Color=Shade(copy.Color);
                return copy;
            }
            if(brush is GradientBrush gradient)
            {
                var copy=gradient.CloneCurrentValue();
                foreach(var stop in copy.GradientStops) stop.Color=Shade(stop.Color);
                return copy;
            }
            return brush;
        }

        public object[] ConvertBack(object value,Type[] targetTypes,object parameter,CultureInfo culture)=>throw new NotSupportedException();
    }

    private static double LocalLineHeightMultiplier(SceneNode node)=>node.Type is ("TextLabel" or "TextButton") && float.IsFinite(node.TextLineHeight)
        ?Math.Clamp(node.TextLineHeight,1,3):1;

    private static TextTrimming LocalTextTrimming(SceneNode node)=>node.Type is ("TextLabel" or "TextButton")
        ? node.TextTruncate switch {"AtEnd"=>TextTrimming.WordEllipsis,"SplitWord"=>TextTrimming.CharacterEllipsis,_=>TextTrimming.None}
        : TextTrimming.None;

    private sealed class StrokeTextVisual : FrameworkElement
    {
        private readonly double fontSize;
        private readonly bool wraps;
        private readonly TextTrimming trimming;
        private readonly double lineHeightMultiplier;
        private readonly TextAlignment horizontal;
        private readonly VerticalAlignment vertical;
        private readonly Brush foreground;
        private readonly IReadOnlyList<SceneNode> strokes;
        private string text;
        private string textDirection="Auto";
        private bool richText;
        private double textTransparency;
        private double richSizeScale=1;
        private int maxVisibleGraphemes=-1;
        private Typeface typeface=new(SystemFonts.MessageFontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal);

        public StrokeTextVisual(string text, double fontSize, double width, double height, bool wraps, Brush foreground, IReadOnlyList<SceneNode> strokes, TextAlignment horizontal, VerticalAlignment vertical,TextTrimming trimming=TextTrimming.None,double lineHeightMultiplier=1)
        {
            this.text = text;
            this.fontSize = fontSize;
            this.wraps = wraps;
            this.trimming=trimming;
            this.lineHeightMultiplier=lineHeightMultiplier;
            this.horizontal = horizontal;
            this.vertical = vertical;
            this.foreground = foreground;
            this.strokes = strokes;
            Width = width;
            Height = height;
            IsHitTestVisible = false;
        }

        public TextBlock CreateMeasurementProbe()
        {
            var probe=new TextBlock
            {
                Text = text, FontFamily = typeface.FontFamily, FontWeight=typeface.Weight, FontStyle=typeface.Style, FontSize = fontSize,
                TextWrapping = wraps ? TextWrapping.Wrap : TextWrapping.NoWrap, TextTrimming = TextTrimming.None,
                FlowDirection=NativeTextFlow(textDirection,text),
                LineHeight=lineHeightMultiplier>1?typeface.FontFamily.LineSpacing*fontSize*lineHeightMultiplier:double.NaN,
                LineStackingStrategy=lineHeightMultiplier>1?LineStackingStrategy.BlockLineHeight:LineStackingStrategy.MaxHeight
            };
            if(richText)
            {
                ApplyRichRuns(probe,LocalRichText.Parse(text),false,textTransparency,sizeScale:richSizeScale);
                probe.FlowDirection=NativeTextFlow(textDirection,probe.Text);
            }
            return probe;
        }

        public void SetVisibleGraphemes(int limit)
        {
            maxVisibleGraphemes=limit;
            InvalidateVisual();
        }

        public void SetRichText(double transparency,double scaledBaseSize=0,bool enabled=true)
        {
            richText=enabled;
            textTransparency=transparency;
            richSizeScale=scaledBaseSize>0?fontSize/scaledBaseSize:1;
            InvalidateVisual();
        }

        public void SetTypeface(Typeface value)
        {
            typeface=value;
            InvalidateVisual();
        }

        public void SetTextDirection(string value)
        {
            textDirection=value;
            InvalidateVisual();
        }

        public void SetText(string value)
        {
            text = value;
            Visibility = string.IsNullOrEmpty(value) ? Visibility.Collapsed : Visibility.Visible;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            var document=richText?LocalRichText.Parse(text):null;
            var rendered=document?.Text??text;
            var visibleLength=LocalVisibleGraphemes.VisibleLength(rendered,maxVisibleGraphemes);
            var limited=visibleLength<rendered.Length;
            var painted=new List<(FormattedText Text,Point Position,int Visible,int Length)>();
            FormattedText Format(string value,double height,int offset=0)
            {
                var formatted=new FormattedText(value,System.Globalization.CultureInfo.CurrentCulture,NativeTextFlow(textDirection,value),
                    typeface,fontSize,foreground,VisualTreeHelper.GetDpi(this).PixelsPerDip)
                    {MaxTextHeight=Math.Max(1,height)};
                if(lineHeightMultiplier>1)formatted.LineHeight=typeface.FontFamily.LineSpacing*fontSize*lineHeightMultiplier;
                if(document is not null)
                {
                    var position=0;
                    foreach(var segment in document.Segments)
                    {
                        var start=Math.Max(position,offset);
                        var end=Math.Min(position+segment.Text.Length,offset+value.Length);
                        if(end>start)
                        {
                            var index=start-offset;var count=end-start;
                            if(segment.Style.NativeFamily is {} family)formatted.SetFontFamily(new FontFamily(family),index,count);
                            if(segment.Style.EffectiveWeight is {} weight)formatted.SetFontWeight(FontWeight.FromOpenTypeWeight(weight),index,count);
                            if(segment.Style.Size is {} size)formatted.SetFontSize(LocalRichText.RenderSize(size,richSizeScale),index,count);
                            if(segment.Style.EffectiveItalic)formatted.SetFontStyle(FontStyles.Italic,index,count);
                            if(segment.Style.Underline||segment.Style.Strike)formatted.SetTextDecorations(RichDecorations(segment.Style),index,count);
                            if(segment.Style.Color is { } color)formatted.SetForegroundBrush(RichOpacity(RichForeground(color,textTransparency),segment.Style.Transparency),index,count);
                            else if(segment.Style.Transparency is {} opacity)formatted.SetForegroundBrush(RichOpacity(foreground,opacity),index,count);
                        }
                        position+=segment.Text.Length;
                    }
                }
                if(limited)
                {
                    var visible=Math.Clamp(visibleLength-offset,0,value.Length);
                    if(visible<value.Length)formatted.SetForegroundBrush(Brushes.Transparent,visible,value.Length-visible);
                }
                return formatted;
            }
            Geometry geometry;
            if(!wraps && trimming!=TextTrimming.None)
            {
                var lines=new List<(FormattedText Text,int Visible,int Length)>();
                var usedHeight=0d;
                var offset=0;
                while(offset<=rendered.Length)
                {
                    if(usedHeight>=ActualHeight)break;
                    var end=rendered.IndexOfAny(['\r','\n'],offset);
                    if(end<0)end=rendered.Length;
                    var line=rendered[offset..end];
                    var formatted=Format(line.Length==0?" ":line,ActualHeight-usedHeight,offset);
                    var visible=Math.Clamp(visibleLength-offset,0,line.Length);
                    offset=end+1;
                    if(end+1<rendered.Length&&rendered[end]=='\r'&&rendered[end+1]=='\n')offset++;
                    formatted.MaxTextWidth=Math.Max(1,ActualWidth);
                    formatted.MaxLineCount=1;
                    formatted.Trimming=trimming;
                    formatted.TextAlignment=horizontal;
                    if(formatted.Height>ActualHeight-usedHeight && lines.Count>0)break;
                    lines.Add((formatted,visible,line.Length));
                    usedHeight+=formatted.Height;
                }
                var group=new GeometryGroup();
                var spare=Math.Max(0,ActualHeight-usedHeight);
                var y=vertical==VerticalAlignment.Bottom?spare:vertical==VerticalAlignment.Center?spare*.5:0;
                foreach(var line in lines)
                {
                    var position=new Point(0,y);
                    group.Children.Add(line.Text.BuildGeometry(position));
                    painted.Add((line.Text,position,line.Visible,line.Length));
                    y+=line.Text.Height;
                }
                geometry=group;
            }
            else
            {
                var formatted=Format(rendered,ActualHeight);
                if(trimming!=TextTrimming.None)formatted.Trimming=trimming;
                formatted.MaxTextWidth=wraps?Math.Max(1,ActualWidth):Math.Max(1,formatted.WidthIncludingTrailingWhitespace);
                formatted.TextAlignment=wraps?horizontal:TextAlignment.Left;
                var spareWidth=Math.Max(0,ActualWidth-formatted.WidthIncludingTrailingWhitespace);
                var left=wraps?0:horizontal==TextAlignment.Right?spareWidth:horizontal==TextAlignment.Center?spareWidth*.5:0;
                var spareHeight=Math.Max(0,ActualHeight-formatted.Height);
                var top=vertical==VerticalAlignment.Bottom?spareHeight:vertical==VerticalAlignment.Center?spareHeight*.5:0;
                var position=new Point(left,top);
                geometry=formatted.BuildGeometry(position);
                painted.Add((formatted,position,visibleLength,rendered.Length));
            }
            void DrawStrokes(Geometry shape)
            {
                foreach (var stroke in strokes.OrderBy(child => child.ZIndex))
            {
                var color = WithTransparency(ColorFrom(stroke.StrokeColor, Colors.White), stroke.Transparency);
                var gradient = stroke.Children.FirstOrDefault(child => child.Type == "UIGradient" && child.Enabled);
                var brush = gradient is null ? new SolidColorBrush(color) : GradientBrush(gradient, color);
                var join = stroke.StrokeLineJoinMode switch
                {
                    "Bevel" => PenLineJoin.Bevel,
                    "Miter" => PenLineJoin.Miter,
                    _ => PenLineJoin.Round
                };
                drawingContext.DrawGeometry(null, new Pen(brush, LocalStrokeSizing.TextThickness(stroke,fontSize)) { LineJoin = join }, shape);
            }
            }
            if(limited)
            {
                foreach(var entry in painted)
                {
                    if(entry.Visible==0)continue;
                    var shape=entry.Text.BuildGeometry(entry.Position);
                    var partial=entry.Visible<entry.Length;
                    if(partial)
                    {
                        var clip=entry.Text.BuildHighlightGeometry(entry.Position,0,entry.Visible);
                        if(clip is null)continue;
                        drawingContext.PushClip(clip);
                    }
                    DrawStrokes(shape);
                    drawingContext.DrawText(entry.Text,entry.Position);
                    if(partial)drawingContext.Pop();
                }
            }
            else
            {
                DrawStrokes(geometry);
                if(richText)foreach(var entry in painted)drawingContext.DrawText(entry.Text,entry.Position);
                else drawingContext.DrawGeometry(foreground, null, geometry);
            }
        }
    }

    public static (double Width, double Height) MeasureLocalText(LocalTextMeasureRequest request, double pixelsPerDip)
    {
        var document=request.RichText?LocalRichText.Parse(request.Text):null;
        var rendered=document?.Text??request.Text;
        if(rendered.Length==0)return (0,0);
        var face = new Typeface(new FontFamily(request.NativeFamily),
            request.Italic ? FontStyles.Italic : FontStyles.Normal,
            FontWeight.FromOpenTypeWeight(request.Weight), FontStretches.Normal);
        var text = new FormattedText(rendered, System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight, face, request.Size, Brushes.Black, pixelsPerDip)
        {
            Trimming = TextTrimming.None
        };
        if(document is not null)
        {
            var offset=0;
            foreach(var segment in document.Segments)
            {
                var count=segment.Text.Length;
                if(count>0)
                {
                    if(segment.Style.NativeFamily is {} family)text.SetFontFamily(new FontFamily(family),offset,count);
                    if(segment.Style.EffectiveWeight is {} weight)text.SetFontWeight(FontWeight.FromOpenTypeWeight(weight),offset,count);
                    if(segment.Style.Size is {} size)text.SetFontSize(LocalRichText.RenderSize(size),offset,count);
                    if(segment.Style.EffectiveItalic)text.SetFontStyle(FontStyles.Italic,offset,count);
                    if(segment.Style.Underline||segment.Style.Strike)text.SetTextDecorations(RichDecorations(segment.Style),offset,count);
                }
                offset+=count;
            }
        }
        if (request.Width > 0) text.MaxTextWidth = request.Width;
        if (request.Height > 0) text.MaxTextHeight = request.Height;
        return (text.WidthIncludingTrailingWhitespace, text.Height);
    }

    private static double FontSizeFor(SceneNode node, double width, double height)
    {
        if (node.Type is not ("TextLabel" or "TextButton" or "TextBox")) return 1;
        var constraint = node.Children.FirstOrDefault(child => child.Type == "UITextSizeConstraint");
        var bounds = constraint is null ? (1d,100d) : LocalTextSizeConstraintGeometry.Bounds(constraint.MinTextSize,constraint.MaxTextSize);
        var min=bounds.Item1; var max=bounds.Item2;
        if (!node.TextScaled) return LocalTextSizeConstraintGeometry.Clamp(node.TextSize,min,max);
        var availableWidth = Math.Max(1, width - 8);
        var availableHeight = Math.Max(1, height - 8);
        if (string.IsNullOrEmpty(node.Text)) return LocalTextSizeConstraintGeometry.Clamp(availableHeight,min,max);
        var lower = min;
        var upper = max;
        for (var attempt = 0; attempt < 12; attempt++)
        {
            var candidate = (lower + upper) / 2;
            var probe = new TextBlock { Text = node.Text, FontSize = candidate, TextWrapping = TextWrapping.Wrap,Tag=node.Type=="TextBox"&&(node.GuiRichText||node.MaxVisibleGraphemes>=0)?"LocalTextBoxRich":null };
            ApplyGuiTypeface(probe,node);
            probe.Measure(new Size(availableWidth, double.PositiveInfinity));
            if (probe.DesiredSize.Width <= availableWidth + .5 && probe.DesiredSize.Height <= availableHeight + .5) lower = candidate;
            else upper = candidate;
        }
        return lower;
    }

    private static Grid CreateImageLabel(SceneNode node, GameProject project, Brush background)
    {
        var grid = new Grid { Background = background, ClipToBounds = true };
        grid.Children.Add(CreateImageContent(node, project));
        return grid;
    }

    private static Button CreateImageButton(SceneNode node, GameProject project, Brush background)
    {
        FrameworkElement Image(string? assetOverride = null) => CreateImageContent(node, project, assetOverride);
        var button = new Button { Content = Image(), Background = background, BorderThickness = new Thickness(0), Padding = new Thickness(0), ClipToBounds = true, HorizontalContentAlignment=HorizontalAlignment.Stretch, VerticalContentAlignment=VerticalAlignment.Stretch };
        var hover = string.IsNullOrWhiteSpace(node.HoverImage) ? null : Image(node.HoverImage);
        var pressed = string.IsNullOrWhiteSpace(node.PressedImage) ? null : Image(node.PressedImage);
        button.MouseEnter += (_, _) => { if (hover is not null) button.Content = hover; };
        button.MouseLeave += (_, _) => button.Content = Image();
        button.PreviewMouseLeftButtonDown += (_, _) => { if (pressed is not null) button.Content = pressed; };
        button.PreviewMouseLeftButtonUp += (_, _) => button.Content = button.IsMouseOver ? hover ?? Image() : Image();
        return button;
    }

    private static FrameworkElement CreateImageContent(SceneNode node, GameProject project, string? assetOverride = null)
    {
        var source = ImageRectFor(node, project, assetOverride);
        if (node.ScaleType == "Slice" && source is BitmapSource bitmap && node.SliceCenter is { Length: >= 4 } center)
            return ApplyImageResampling(CreateSlicedImage(bitmap, center, node.SliceScale),node.ImageResampleMode);
        if (node.ScaleType == "Tile" && source is not null)
        {
            var brush = new ImageBrush(source)
            {
                TileMode = TileMode.Tile,
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = new Rect(0,0,1,1),
                Stretch = Stretch.Fill
            };
            var tile=new Border { Background=brush,ClipToBounds=true };
            void UpdateViewport()
            {
                var size=LocalImageSampling.ResolveTileSize(node.ImageTileSizeScale,node.ImageTileSizeOffset,tile.ActualWidth,tile.ActualHeight);
                brush.Viewport=new Rect(0,0,size.Width,size.Height);
            }
            tile.SizeChanged+=(_,_)=>UpdateViewport();
            UpdateViewport();
            return ApplyImageResampling(tile,node.ImageResampleMode);
        }
        var stretch = node.ScaleType switch
        {
            "Fit" => Stretch.Uniform,
            "Crop" => Stretch.UniformToFill,
            _ => Stretch.Fill
        };
        return ApplyImageResampling(new Image { Source = source, Stretch = stretch, ClipToBounds = true },node.ImageResampleMode);
    }

    private static FrameworkElement ApplyImageResampling(FrameworkElement element,string mode)
    {
        var scaling=mode=="Pixelated"?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.Linear;
        void Apply(FrameworkElement visual)
        {
            RenderOptions.SetBitmapScalingMode(visual,scaling);
            if(visual is Panel panel)
                foreach(var child in panel.Children.OfType<FrameworkElement>())Apply(child);
        }
        Apply(element);
        return element;
    }

    private static Grid CreateSlicedImage(BitmapSource source, float[] center, float sliceScale)
    {
        if (source.PixelWidth <= 0 || source.PixelHeight <= 0)
            return new Grid { ClipToBounds = true, Children = { new Image { Source = source, Stretch = Stretch.Fill } } };
        var x1 = Math.Clamp((int)MathF.Floor(center[0]), 0, source.PixelWidth);
        var y1 = Math.Clamp((int)MathF.Floor(center[1]), 0, source.PixelHeight);
        var x2 = Math.Clamp((int)MathF.Floor(center[2]), x1, source.PixelWidth);
        var y2 = Math.Clamp((int)MathF.Floor(center[3]), y1, source.PixelHeight);
        if (x1 == 0 && y1 == 0 && x2 == 0 && y2 == 0)
            return new Grid { ClipToBounds = true, Children = { new Image { Source = source, Stretch = Stretch.Fill } } };

        var scale = float.IsFinite(sliceScale) ? Math.Clamp(sliceScale, .01f, 100) : 1;
        var widths = new[] { x1 * source.Width / source.PixelWidth * scale, (x2 - x1) * source.Width / source.PixelWidth, (source.PixelWidth - x2) * source.Width / source.PixelWidth * scale };
        var heights = new[] { y1 * source.Height / source.PixelHeight * scale, (y2 - y1) * source.Height / source.PixelHeight, (source.PixelHeight - y2) * source.Height / source.PixelHeight * scale };
        var grid = new Grid { ClipToBounds = true };
        for (var index = 0; index < 3; index++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = index == 1 ? new GridLength(1, GridUnitType.Star) : new GridLength(widths[index]) });
            grid.RowDefinitions.Add(new RowDefinition { Height = index == 1 ? new GridLength(1, GridUnitType.Star) : new GridLength(heights[index]) });
        }
        void FitSliceBands(double available, double first, double last, Action<double, double> apply)
        {
            if (!double.IsFinite(available) || available <= 0) return;
            var total = first + last;
            var factor = total > available && total > 0 ? available / total : 1;
            apply(first * factor, last * factor);
        }
        void FitSliceToSize()
        {
            FitSliceBands(grid.ActualWidth, widths[0], widths[2], (first, last) =>
            {
                grid.ColumnDefinitions[0].Width = new GridLength(first);
                grid.ColumnDefinitions[2].Width = new GridLength(last);
            });
            FitSliceBands(grid.ActualHeight, heights[0], heights[2], (first, last) =>
            {
                grid.RowDefinitions[0].Height = new GridLength(first);
                grid.RowDefinitions[2].Height = new GridLength(last);
            });
        }
        grid.SizeChanged += (_, _) => FitSliceToSize();
        var xEdges = new[] { 0, x1, x2 };
        var xEnds = new[] { x1, x2, source.PixelWidth };
        var yEdges = new[] { 0, y1, y2 };
        var yEnds = new[] { y1, y2, source.PixelHeight };
        for (var row = 0; row < 3; row++)
        for (var column = 0; column < 3; column++)
        {
            var cropWidth = xEnds[column] - xEdges[column];
            var cropHeight = yEnds[row] - yEdges[row];
            if (cropWidth <= 0 || cropHeight <= 0) continue;
            var crop = new CroppedBitmap(source, new Int32Rect(xEdges[column], yEdges[row], cropWidth, cropHeight));
            if (crop.CanFreeze) crop.Freeze();
            var image = new Image { Source = crop, Stretch = Stretch.Fill };
            Grid.SetColumn(image, column);
            Grid.SetRow(image, row);
            grid.Children.Add(image);
        }
        return grid;
    }

    private static Grid CreateVideoFrame(SceneNode node, GameProject project, Brush background, Action<SceneNode, string>? propertyChanged)
    {
        var grid = new Grid { Background = background, ClipToBounds = true };
        string path;
        try { path = GameProjectStore.GetSafeAssetFilePathInAssets(project, node.Video); }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { path = string.Empty; }
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return grid;
        var media = new MediaElement
        {
            Source = new Uri(path, UriKind.Absolute),
            LoadedBehavior = MediaState.Manual,
            UnloadedBehavior = MediaState.Stop,
            Stretch = Stretch.Uniform,
            Volume = Math.Clamp(node.Volume, 0, 1),
            Tag = node
        };
        media.Loaded += (_, _) =>
        {
            if (node.Playing) media.Play();
        };
        media.MediaOpened += (_, _) =>
        {
            var seconds = float.IsFinite(node.VideoTimePosition) ? Math.Clamp(node.VideoTimePosition,0,86400) : 0;
            if(media.NaturalDuration.HasTimeSpan) seconds=(float)Math.Min(seconds,media.NaturalDuration.TimeSpan.TotalSeconds);
            if(seconds>0)media.Position=TimeSpan.FromSeconds(seconds);
        };
        media.MediaEnded += (_, _) =>
        {
            if (node.Looped)
            {
                media.Position = TimeSpan.Zero;
                media.Play();
            }
            else if (node.Playing)
            {
                node.Playing = false;
                propertyChanged?.Invoke(node, "Playing");
            }
        };
        media.MediaFailed += (_, _) =>
        {
            if (!node.Playing) return;
            node.Playing = false;
            propertyChanged?.Invoke(node, "Playing");
        };
        grid.Children.Add(media);
        return grid;
    }

    private static FrameworkElement CreateViewportFrame(SceneNode node, GameProject project)
    {
        var container = new Grid { Background = BackgroundFor(node), ClipToBounds = true };
        var viewport = new Viewport3D { ClipToBounds = true,Opacity=1-Math.Clamp(node.ImageTransparency,0,1) };
        var tint=ColorFrom(node.ImageColor3,Colors.White);
        if(tint.R!=255||tint.G!=255||tint.B!=255)
            viewport.Effect=new LocalCanvasGroupTintEffect { Tint=Color.FromRgb(tint.R,tint.G,tint.B) };
        var allNodes = GameProjectStore.Flatten(project).ToArray();
        var camera = allNodes.FirstOrDefault(item => item.Id == node.ViewportCurrentCameraId && item.Type is ("Camera" or "ViewportCamera"));
        if (camera is null) return container;
        var cameraPosition = camera.Position;
        var rotation = camera.Rotation;
        var yaw = rotation[1] * Math.PI / 180;
        var pitch = rotation[0] * Math.PI / 180;
        var direction = new Vector3D(Math.Sin(yaw) * Math.Cos(pitch), -Math.Sin(pitch), -Math.Cos(yaw) * Math.Cos(pitch));
        viewport.Camera = new PerspectiveCamera
        {
            Position = new Point3D(cameraPosition[0], cameraPosition[1], cameraPosition[2]),
            LookDirection = direction,
            UpDirection = new Vector3D(0, 1, 0),
            FieldOfView = Math.Clamp(camera.FieldOfView, 10, 120)
        };
        if(camera.Type=="ViewportCamera"&&LocalViewportCameraMath.TryFrame(camera,out var authored))
        {
            var authoredCamera=new PerspectiveCamera
            {
                Position=new Point3D(authored[0],authored[1],authored[2]),
                LookDirection=new Vector3D(-authored[5],-authored[8],-authored[11]),
                UpDirection=new Vector3D(authored[4],authored[7],authored[10]),
                FieldOfView=Math.Clamp(camera.FieldOfView,1,120)
            };
            viewport.Camera=authoredCamera;
            viewport.SizeChanged+=(_,_) =>
            {
                if(viewport.ActualWidth<=0||viewport.ActualHeight<=0)return;
                double horizontal=2*Math.Atan(Math.Tan(camera.FieldOfView*Math.PI/360)*viewport.ActualWidth/viewport.ActualHeight)*180/Math.PI;
                authoredCamera.FieldOfView=Math.Clamp(horizontal,1,179);
            };
        }
        var scene = new Model3DGroup();
        scene.Children.Add(new AmbientLight(ColorFrom(node.ViewportAmbientColor,Color.FromRgb(200,200,200))));
        if(LocalViewportLighting.Direction(node.ViewportLightDirection) is {} illumination)
            scene.Children.Add(new DirectionalLight(ColorFrom(node.ViewportLightColor,Color.FromRgb(140,140,140)),
                new Vector3D(illumination[0],illumination[1],illumination[2])));
        var bodyColorOverrides = BodyColorsService.BuildOverrides(node);
        foreach (var part in GameProjectStore.Flatten(node.Children).Where(SceneNodeTypes.IsBasePart).Take(1000))
        {
            if (!part.Visible || part.Transparency >= 1) continue;
            var color = ColorFrom(bodyColorOverrides.GetValueOrDefault(part.Id, part.Color), Colors.LightGray);
            color.A = (byte)Math.Round(color.A * (1 - Math.Clamp(part.Transparency, 0, 1)));
            var brush = new SolidColorBrush(color);
            var material = new DiffuseMaterial(brush);
            var geometry = CreateViewportGeometry(part, project);
            var transform = new Transform3DGroup();
            transform.Children.Add(new ScaleTransform3D(Math.Max(.001, part.Size[0]), Math.Max(.001, part.Size[1]), Math.Max(.001, part.Size[2])));
            transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), part.Rotation[0])));
            transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), part.Rotation[1])));
            transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), part.Rotation[2])));
            transform.Children.Add(new TranslateTransform3D(part.Position[0], part.Position[1], part.Position[2]));
            scene.Children.Add(new GeometryModel3D(geometry, material) { BackMaterial = material, Transform = transform });
        }
        viewport.Children.Add(new ModelVisual3D { Content = scene });
        container.Children.Add(viewport);
        return container;
    }

    private static MeshGeometry3D CreateViewportGeometry(SceneNode node, GameProject project)
    {
        if (node.Type == "MeshPart" && !string.IsNullOrWhiteSpace(node.Asset))
        {
            try
            {
                var path = GameProjectStore.GetSafeAssetFilePathInAssets(project, node.Asset);
                if (File.Exists(path))
                    return Path.GetExtension(path).ToLowerInvariant() is ".glb" or ".gltf"
                        ? ReadViewportGltf(path, project)
                        : ReadViewportObj(path);
            }
            catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or JsonException or InvalidOperationException or OverflowException or FormatException) { }
        }
        if (node.Type == "Part" && node.Shape == "Ball") return CreateViewportSphere();
        if (node.Type == "Part" && node.Shape == "Cylinder") return CreateViewportCylinder();
        if (SceneNodeTypes.IsWedgeShape(node)) return CreateViewportWedge(false);
        if (SceneNodeTypes.IsCornerWedgeShape(node)) return CreateViewportWedge(true);
        if (node.Type == "SpawnLocation") return CreateViewportSpawnLocation();
        if (node.Type is "Seat" or "VehicleSeat") return CreateViewportSeat();
        if (node.Type == "TrussPart") return CreateViewportTruss();

        var mesh = new MeshGeometry3D();
        AddViewportBox(mesh, new Point3D(0, 0, 0), 1, 1, 1);
        return mesh;
    }

    private static MeshGeometry3D ReadViewportObj(string path)
    {
        var vertices = new List<Point3D>();
        var mesh = new MeshGeometry3D();
        foreach (var line in File.ReadLines(path))
        {
            var fields = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (fields.Length == 4 && fields[0] == "v"
                && double.TryParse(fields[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x)
                && double.TryParse(fields[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y)
                && double.TryParse(fields[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z))
                vertices.Add(new Point3D(x, y, z));
            if (fields.Length < 4 || fields[0] != "f") continue;
            var indices = fields.Skip(1).Select(field => int.TryParse(field.Split('/')[0], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var index)
                ? index < 0 ? vertices.Count + index : index - 1 : -1).ToArray();
            for (var index = 1; index < indices.Length - 1; index++)
                if (indices[0] >= 0 && indices[index] >= 0 && indices[index + 1] >= 0
                    && indices[0] < vertices.Count && indices[index] < vertices.Count && indices[index + 1] < vertices.Count)
                    AddViewportTriangle(mesh, vertices[indices[0]], vertices[indices[index]], vertices[indices[index + 1]], orientAwayFromOrigin: false);
        }
        return mesh.Positions.Count > 0 ? mesh : CreateViewportBoxGeometry();
    }

    private static MeshGeometry3D ReadViewportGltf(string path, GameProject project)
    {
        var builder = GltfMeshReader.Read(path, project, out _);
        var mesh = new MeshGeometry3D();
        foreach (var index in builder.TriangleIndices)
        {
            if (index < 0 || index >= builder.Positions.Count) continue;
            var position = builder.Positions[index];
            mesh.Positions.Add(new Point3D(position.X, position.Y, position.Z));
            mesh.TriangleIndices.Add(mesh.Positions.Count - 1);
        }
        return mesh.Positions.Count > 0 ? mesh : CreateViewportBoxGeometry();
    }

    private static MeshGeometry3D CreateViewportBoxGeometry()
    {
        var mesh = new MeshGeometry3D();
        AddViewportBox(mesh, new Point3D(0, 0, 0), 1, 1, 1);
        return mesh;
    }

    private static void AddViewportBox(MeshGeometry3D mesh, Point3D center, double x, double y, double z)
    {
        var hx = x * .5; var hy = y * .5; var hz = z * .5;
        var a = new Point3D(center.X - hx, center.Y - hy, center.Z - hz);
        var b = new Point3D(center.X + hx, center.Y - hy, center.Z - hz);
        var c = new Point3D(center.X + hx, center.Y + hy, center.Z - hz);
        var d = new Point3D(center.X - hx, center.Y + hy, center.Z - hz);
        var e = new Point3D(center.X - hx, center.Y - hy, center.Z + hz);
        var f = new Point3D(center.X + hx, center.Y - hy, center.Z + hz);
        var g = new Point3D(center.X + hx, center.Y + hy, center.Z + hz);
        var h = new Point3D(center.X - hx, center.Y + hy, center.Z + hz);
        AddViewportQuad(mesh, a, b, c, d); AddViewportQuad(mesh, f, e, h, g);
        AddViewportQuad(mesh, e, a, d, h); AddViewportQuad(mesh, b, f, g, c);
        AddViewportQuad(mesh, d, c, g, h); AddViewportQuad(mesh, e, f, b, a);
    }

    private static MeshGeometry3D CreateViewportSphere()
    {
        var mesh = new MeshGeometry3D();
        const int longitude = 24, latitude = 16;
        for (var row = 0; row < latitude; row++)
        for (var column = 0; column < longitude; column++)
        {
            var a = SpherePoint(row, column, latitude, longitude);
            var b = SpherePoint(row + 1, column, latitude, longitude);
            var c = SpherePoint(row + 1, column + 1, latitude, longitude);
            var d = SpherePoint(row, column + 1, latitude, longitude);
            AddViewportTriangle(mesh, a, b, c); AddViewportTriangle(mesh, a, c, d);
        }
        return mesh;
    }

    private static Point3D SpherePoint(int row, int column, int latitude, int longitude)
    {
        var theta = Math.PI * row / latitude;
        var phi = Math.PI * 2 * column / longitude;
        return new Point3D(.5 * Math.Sin(theta) * Math.Cos(phi), .5 * Math.Cos(theta), .5 * Math.Sin(theta) * Math.Sin(phi));
    }

    private static MeshGeometry3D CreateViewportCylinder()
    {
        var mesh = new MeshGeometry3D();
        const int segments = 32;
        for (var segment = 0; segment < segments; segment++)
        {
            var a = 2 * Math.PI * segment / segments;
            var b = 2 * Math.PI * (segment + 1) / segments;
            var bottomA = new Point3D(.5 * Math.Cos(a), -.5, .5 * Math.Sin(a));
            var bottomB = new Point3D(.5 * Math.Cos(b), -.5, .5 * Math.Sin(b));
            var topA = new Point3D(bottomA.X, .5, bottomA.Z);
            var topB = new Point3D(bottomB.X, .5, bottomB.Z);
            AddViewportQuad(mesh, bottomA, bottomB, topB, topA);
            AddViewportTriangle(mesh, new Point3D(0, -.5, 0), bottomB, bottomA);
            AddViewportTriangle(mesh, new Point3D(0, .5, 0), topA, topB);
        }
        return mesh;
    }

    private static MeshGeometry3D CreateViewportWedge(bool corner)
    {
        var mesh = new MeshGeometry3D();
        var a = new Point3D(-.5, -.5, -.5); var b = new Point3D(.5, -.5, -.5);
        var c = new Point3D(.5, -.5, .5); var d = new Point3D(-.5, -.5, .5);
        var e = new Point3D(-.5, .5, .5); var f = new Point3D(.5, .5, .5);
        AddViewportQuad(mesh, a, b, c, d);
        if (corner)
        {
            AddViewportTriangle(mesh, a, d, e); AddViewportTriangle(mesh, d, c, e);
            AddViewportTriangle(mesh, c, b, e); AddViewportTriangle(mesh, b, a, e);
        }
        else
        {
            AddViewportQuad(mesh, d, c, f, e); AddViewportQuad(mesh, a, e, f, b);
            AddViewportTriangle(mesh, a, d, e); AddViewportTriangle(mesh, b, f, c);
        }
        return mesh;
    }

    private static MeshGeometry3D CreateViewportSpawnLocation()
    {
        var mesh = new MeshGeometry3D();
        AddViewportBox(mesh, new Point3D(0, -.06, 0), 1, .88, 1);
        AddViewportBox(mesh, new Point3D(0, .41, 0), .65, .06, .13);
        AddViewportBox(mesh, new Point3D(0, .41, 0), .13, .06, .65);
        return mesh;
    }

    private static MeshGeometry3D CreateViewportSeat()
    {
        var mesh = new MeshGeometry3D();
        AddViewportBox(mesh, new Point3D(0, .25, 0), 1, .5, 1);
        AddViewportBox(mesh, new Point3D(0, .08, .42), 1, .84, .16);
        return mesh;
    }

    private static MeshGeometry3D CreateViewportTruss()
    {
        var mesh = new MeshGeometry3D();
        foreach (var x in new[] { -.42, .42 })
        foreach (var z in new[] { -.42, .42 })
            AddViewportBox(mesh, new Point3D(x, 0, z), .12, 1, .12);
        foreach (var y in new[] { -.42, 0d, .42 })
        {
            AddViewportBox(mesh, new Point3D(0, y, -.42), .9, .1, .1);
            AddViewportBox(mesh, new Point3D(0, y, .42), .9, .1, .1);
            AddViewportBox(mesh, new Point3D(-.42, y, 0), .1, .1, .9);
            AddViewportBox(mesh, new Point3D(.42, y, 0), .1, .1, .9);
        }
        AddViewportSegment(mesh, new Point3D(-.42, -.42, -.42), new Point3D(.42, .42, -.42), .045);
        AddViewportSegment(mesh, new Point3D(.42, -.42, .42), new Point3D(-.42, .42, .42), .045);
        return mesh;
    }

    private static void AddViewportSegment(MeshGeometry3D mesh, Point3D start, Point3D end, double thickness)
    {
        var axis = end - start;
        var length = axis.Length;
        if (length < 1e-9) return;
        axis.Normalize();
        var up = Math.Abs(Vector3D.DotProduct(axis, new Vector3D(0, 1, 0))) > .98 ? new Vector3D(1, 0, 0) : new Vector3D(0, 1, 0);
        var side = Vector3D.CrossProduct(axis, up);
        side.Normalize();
        var vertical = Vector3D.CrossProduct(side, axis);
        vertical.Normalize();
        var half = thickness * .5;
        var a = start + side * half + vertical * half;
        var b = start - side * half + vertical * half;
        var c = end - side * half + vertical * half;
        var d = end + side * half + vertical * half;
        var e = start + side * half - vertical * half;
        var f = start - side * half - vertical * half;
        var g = end - side * half - vertical * half;
        var h = end + side * half - vertical * half;
        AddViewportQuad(mesh, a, b, c, d); AddViewportQuad(mesh, f, e, h, g);
        AddViewportQuad(mesh, e, a, d, h); AddViewportQuad(mesh, b, f, g, c);
        AddViewportQuad(mesh, d, c, g, h); AddViewportQuad(mesh, e, f, b, a);
    }

    private static void AddViewportQuad(MeshGeometry3D mesh, Point3D a, Point3D b, Point3D c, Point3D d)
    {
        AddViewportTriangle(mesh, a, b, c); AddViewportTriangle(mesh, a, c, d);
    }

    private static void AddViewportTriangle(MeshGeometry3D mesh, Point3D a, Point3D b, Point3D c, bool orientAwayFromOrigin = true)
    {
        var normal = Vector3D.CrossProduct(b - a, c - a);
        if (normal.LengthSquared < 1e-12) return;
        var triangleCenter = new Vector3D((a.X + b.X + c.X) / 3, (a.Y + b.Y + c.Y) / 3, (a.Z + b.Z + c.Z) / 3);
        if (orientAwayFromOrigin && Vector3D.DotProduct(normal, triangleCenter) < 0)
        {
            (b, c) = (c, b);
            normal = -normal;
        }
        normal.Normalize();
        var start = mesh.Positions.Count;
        mesh.Positions.Add(a); mesh.Positions.Add(b); mesh.Positions.Add(c);
        mesh.Normals.Add(normal); mesh.Normals.Add(normal); mesh.Normals.Add(normal);
        mesh.TriangleIndices.Add(start); mesh.TriangleIndices.Add(start + 1); mesh.TriangleIndices.Add(start + 2);
    }

    private static bool IsRenderable(string type) => type is "Frame" or "ScrollingFrame" or "ViewportFrame" or "VideoFrame" or "ImageLabel" or "ImageButton" or "TextLabel" or "TextButton" or "TextBox" or "TextChannelWindow" or "CanvasGroup" or "UICanvasGroup";

    private static IEnumerable<SceneNode> GetRenderableChildren(SceneNode parent)
    {
        foreach (var child in parent.Children)
        {
            if (!child.Visible) continue;
            if (child.Type is "Folder" or "Configuration" or "BindableEvent" or "BindableFunction" or "ModuleScript")
            {
                foreach (var descendant in GetRenderableChildren(child)) yield return descendant;
            }
            else if (!Components.Contains(child.Type) && IsRenderable(child.Type)) yield return child;
        }
    }

    private static Size GetChildrenExtent(SceneNode parent, double availableWidth, double availableHeight)
    {
        var padding = GetPadding(parent, availableWidth, availableHeight);
        var innerWidth = Math.Max(0, availableWidth - padding.Left - padding.Right);
        var innerHeight = Math.Max(0, availableHeight - padding.Top - padding.Bottom);
        var children = GetRenderableChildren(parent).ToArray();
        if(parent.Children.FirstOrDefault(node=>node.Type=="UIPageLayout") is { } pages)
        {
            children=LocalPageLayout.Pages(parent,pages.SortOrder);
            var active=LocalPageLayout.NormalizeIndex(pages.CurrentPageIndex,children.Length,pages.Circular);
            children=active>0?[children[active-1]]:[];
        }
        if (children.Length == 0) return new Size(0, 0);
        var listLayout = parent.Children.FirstOrDefault(node => node.Type == "UIListLayout");
        if (listLayout is not null)
            children = listLayout.SortOrder == "Name"
                ? children.OrderBy(node => node.Name, StringComparer.Ordinal).ToArray()
                : children.OrderBy(node => node.LayoutOrder).ToArray();
        if(listLayout is not null && UsesFlexListPlan(listLayout) && !parent.Children.Any(node=>node.Type=="UIGridLayout"))
        {
            var plan=GetWrappedListLayout(children,listLayout,innerWidth,innerHeight);
            return new Size(Math.Max(availableWidth,padding.Left+plan.Content.Width+padding.Right),
                Math.Max(availableHeight,padding.Top+plan.Content.Height+padding.Bottom));
        }
        var logicalSizes = listLayout is null
            ? children.Select(node => GetElementSize(node, innerWidth, innerHeight)).ToArray()
            : GetListSizes(children, listLayout, innerWidth, innerHeight);
        var elementSizes = children.Select((node, index) =>
        {
            var scale = GetScale(node);
            return new Size(logicalSizes[index].Width * scale, logicalSizes[index].Height * scale);
        }).ToArray();
        var gridLayout = parent.Children.FirstOrDefault(node => node.Type == "UIGridLayout");
        var tableLayout = parent.Children.FirstOrDefault(node => node.Type == "UITableLayout");
        if (gridLayout is not null)
        {
            var grid = GetGridMetrics(gridLayout, innerWidth, innerHeight, children.Length);
            var (columns,rows)=LocalGridPlacement.Dimensions(children.Length,grid.Capacity,gridLayout.FillDirection);
            var contentWidth = columns * grid.CellWidth + Math.Max(0, columns - 1) * grid.GapX;
            var contentHeight = rows * grid.CellHeight + Math.Max(0, rows - 1) * grid.GapY;
            var ordered=gridLayout.SortOrder=="Name"?children.OrderBy(node=>node.Name,StringComparer.Ordinal).ToArray():children.OrderBy(node=>node.LayoutOrder).ToArray();
            for (var index = 0; index < ordered.Length; index++)
            {
                var (column,row)=LocalGridPlacement.Cell(index,ordered.Length,grid.Capacity,gridLayout.FillDirection,gridLayout.GridStartCorner);
                var constrained = ApplyLayoutConstraints(ordered[index], grid.CellWidth, grid.CellHeight, innerWidth, innerHeight);
                contentWidth = Math.Max(contentWidth, column * (grid.CellWidth + grid.GapX) + constrained.Width);
                contentHeight = Math.Max(contentHeight, row * (grid.CellHeight + grid.GapY) + constrained.Height);
            }
            return new Size(Math.Max(availableWidth, padding.Left + contentWidth + padding.Right),
                Math.Max(availableHeight, padding.Top + contentHeight + padding.Bottom));
        }
        if (listLayout is not null)
        {
            var listSpacing = GetListSpacing(listLayout, innerWidth, innerHeight);
            if (listLayout.LayoutDirection == "Horizontal")
            {
                var contentWidth = elementSizes.Sum(size => size.Width) + listSpacing * Math.Max(0, children.Length - 1);
                return new Size(Math.Max(availableWidth, padding.Left + contentWidth + padding.Right), Math.Max(availableHeight, padding.Top + elementSizes.Max(size => size.Height) + padding.Bottom));
            }
            var contentHeight = elementSizes.Sum(size => size.Height) + listSpacing * Math.Max(0, children.Length - 1);
            return new Size(Math.Max(availableWidth, padding.Left + elementSizes.Max(size => size.Width) + padding.Right), Math.Max(availableHeight, padding.Top + contentHeight + padding.Bottom));
        }
        if (tableLayout is not null)
        {
            var columns = Math.Clamp(tableLayout.TableColumns, 1, 24);
            var tablePad = LocalTableLayoutGeometry.ResolvePadding(tableLayout.TablePaddingScale,tableLayout.TablePadding,innerWidth,innerHeight);
            var cellWidth = Math.Max(1, (innerWidth - tablePad.Horizontal * 2) / columns);
            var ordered = children.OrderBy(node => node.LayoutOrder).ToArray();
            var tableRows = LocalTableLayoutGeometry.Rows(TableHeights(ordered,innerWidth,innerHeight,cellWidth,columns,tableLayout), columns, tableLayout.LayoutSpacing, tableLayout.TableMajorAxis);
            var contentHeight = tablePad.Vertical * 2 + tableRows.Extent;
            return new Size(availableWidth, Math.Max(availableHeight, padding.Top + contentHeight + padding.Bottom));
        }
        var right = children.Select((node, index) => padding.Left + node.PositionScale[0] * innerWidth + node.Position[0]
            + elementSizes[index].Width * (1 - Math.Clamp(node.AnchorPoint[0], 0, 1))).Max();
        var bottom = children.Select((node, index) => padding.Top + node.PositionScale[1] * innerHeight + node.Position[1]
            + elementSizes[index].Height * (1 - Math.Clamp(node.AnchorPoint[1], 0, 1))).Max();
        return new Size(Math.Max(availableWidth, right + padding.Right), Math.Max(availableHeight, bottom + padding.Bottom));
    }

    private static double[] TableHeights(IReadOnlyList<SceneNode> children,double width,double height,double cellWidth,int columns,SceneNode table)
    {
        var result=new double[children.Count];
        for(var i=0;i<children.Count;i++){var cell=LocalTableLayoutGeometry.Cell(i,children.Count,columns,table.TableMajorAxis); var slot=cell.Row*columns+cell.Column; if(slot<result.Length) result[slot]=GetElementSize(children[i],width,height,cellWidth).Height*GetScale(children[i]);}
        return result;
    }

    private static Thickness GetPadding(SceneNode parent, double width, double height)
    {
        var node = parent.Children.FirstOrDefault(child => child.Type == "UIPadding");
        if (node is null) return new Thickness(0);
        static double Resolve(float[] value, double dimension) =>
            value.Length >= 2 && float.IsFinite(value[0]) && float.IsFinite(value[1])
                ? Math.Clamp(value[0] * dimension + value[1], 0, dimension)
                : 0;
        return new Thickness(
            Resolve(node.PaddingLeft, width),
            Resolve(node.PaddingTop, height),
            Resolve(node.PaddingRight, width),
            Resolve(node.PaddingBottom, height));
    }

    private static double GetScale(SceneNode node)
    {
        var component = node.Children.FirstOrDefault(child => child.Type == "UIScale");
        return component is not null && float.IsFinite(component.Scale)
            ? Math.Clamp(component.Scale, .01f, 100f)
            : 1;
    }

    private readonly record struct GridMetrics(double CellWidth, double CellHeight, double GapX, double GapY, int Capacity);

    private static GridMetrics GetGridMetrics(SceneNode layout, double width, double height, int childCount)
    {
        var cellWidth = Math.Max(1, layout.CellSizeScale[0] * width + layout.CellSize[0]);
        var cellHeight = Math.Max(1, layout.CellSizeScale[1] * height + layout.CellSize[1]);
        var gapX = Math.Max(0, layout.CellPaddingScale[0] * width + layout.CellPadding[0]);
        var gapY = Math.Max(0, layout.CellPaddingScale[1] * height + layout.CellPadding[1]);
        var horizontal = layout.FillDirection != "Vertical";
        var available = horizontal ? width : height;
        var cell = horizontal ? cellWidth : cellHeight;
        var gap = horizontal ? gapX : gapY;
        var naturalCapacity = (int)Math.Min(1000, Math.Max(1, Math.Floor((available + gap) / (cell + gap))));
        var capacity = layout.FillDirectionMaxCells > 0
            ? Math.Min(naturalCapacity, Math.Clamp(layout.FillDirectionMaxCells, 1, 1000))
            : naturalCapacity;
        return new GridMetrics(cellWidth, cellHeight, gapX, gapY, Math.Max(1, Math.Min(capacity, Math.Max(1, childCount))));
    }

    private static Size GetElementSize(SceneNode node, double availableWidth, double availableHeight, double? widthOverride = null)
    {
        var widthReference = node.SizeConstraint == "RelativeYY" ? availableHeight : availableWidth;
        var heightReference = node.SizeConstraint == "RelativeXX" ? availableWidth : availableHeight;
        var width = Math.Max(1, widthOverride ?? node.SizeScale[0] * widthReference + node.Size[0]);
        double height = Math.Max(1, node.SizeScale[1] * heightReference + node.Size[1]);
        var constrained = ApplyLayoutConstraints(node, width, height, availableWidth, availableHeight);
        if (node.Type != "ScrollingFrame" && node.AutomaticSize != "None")
        {
            var children = GetChildrenExtent(node, constrained.Width, constrained.Height);
            var text = GetTextContentExtent(node, constrained.Width, constrained.Height);
            width = node.AutomaticSize is "X" or "XY" ? Math.Max(constrained.Width, Math.Max(children.Width, text.Width)) : constrained.Width;
            height = node.AutomaticSize is "Y" or "XY" ? Math.Max(constrained.Height, Math.Max(children.Height, text.Height)) : constrained.Height;
            constrained = ApplyLayoutConstraints(node, width, height, availableWidth, availableHeight);
        }
        return constrained;
    }

    private static Size GetTextContentExtent(SceneNode node, double width, double height)
    {
        if (node.Type is not ("TextLabel" or "TextButton" or "TextBox") || string.IsNullOrEmpty(node.Text)) return new Size(0, 0);
        var padding = GetPadding(node, width, height);
        var automaticWidth = node.AutomaticSize is "X" or "XY";
        var wrapsText = node.TextWrapped || node.TextScaled;
        var text = new TextBlock
        {
            Text = node.Text,
            Tag=node.Type=="TextBox"&&(node.GuiRichText||node.MaxVisibleGraphemes>=0)?"LocalTextBoxRich":null,
            FontSize = FontSizeFor(node, width, height),
            TextWrapping = wrapsText ? TextWrapping.Wrap : TextWrapping.NoWrap
        };
        ApplyGuiTypeface(text,node);
        var measureWidth = wrapsText && !automaticWidth ? Math.Max(1, width - padding.Left - padding.Right) : double.PositiveInfinity;
        text.Measure(new Size(measureWidth, double.PositiveInfinity));
        return new Size(text.DesiredSize.Width + padding.Left + padding.Right, text.DesiredSize.Height + padding.Top + padding.Bottom);
    }

    private static Size ApplyLayoutConstraints(SceneNode node, double width, double height, double parentWidth, double parentHeight)
    {
        var aspect = node.Children.FirstOrDefault(child => child.Type is "UIAspectRatio" or "UIAspectRatioConstraint");
        if (aspect is not null && aspect.AspectRatio > 0)
        {
            if (aspect.Type == "UIAspectRatioConstraint")
            {
                (width,height)=LocalAspectRatioGeometry.Fit(width,height,parentWidth,parentHeight,aspect.AspectRatio,aspect.AspectType,aspect.DominantAxis);
            }
            else height = width / aspect.AspectRatio;
        }
        return ApplySizeConstraint(node, width, height);
    }

    private static double AlignmentOffset(double available, double occupied, string alignment) => alignment switch
    {
        "Center" => Math.Max(0, available - occupied) / 2,
        "Right" or "Bottom" or "End" => Math.Max(0, available - occupied),
        _ => 0
    };

    private static string GetItemLineAlignment(SceneNode node,SceneNode layout,string layoutAlignment)
    {
        var item = node.Children.FirstOrDefault(child => child.Type == "UIFlexItem");
        return LocalListItemAlignment.Resolve(layout.ItemLineAlignment,item?.ItemLineAlignment,layoutAlignment);
    }

    private static double GetListSpacing(SceneNode layout, double availableWidth, double availableHeight) =>
        Math.Max(0, layout.ListPaddingScale * (layout.LayoutDirection == "Horizontal" ? availableWidth : availableHeight) + layout.LayoutSpacing);

    private sealed record WrappedListPlan(Size[] Sizes,Point[] Positions,Size Content);
    private static bool UsesFlexListPlan(SceneNode layout)=>layout.ListWraps||layout.HorizontalFlex!="None"||layout.VerticalFlex!="None";


    private static WrappedListPlan GetWrappedListLayout(SceneNode[] children,SceneNode layout,double availableWidth,double availableHeight)
    {
        var horizontal=layout.LayoutDirection=="Horizontal";
        var mainCapacity=horizontal?availableWidth:availableHeight;
        var crossCapacity=horizontal?availableHeight:availableWidth;
        var mainAlignment=horizontal?layout.HorizontalAlignment:layout.VerticalAlignment;
        var crossAlignment=horizontal?layout.VerticalAlignment:layout.HorizontalAlignment;
        var mainFlex=horizontal?layout.HorizontalFlex:layout.VerticalFlex;
        var crossFlex=horizontal?layout.VerticalFlex:layout.HorizontalFlex;
        var spacing=GetListSpacing(layout,availableWidth,availableHeight);
        var basis=children.Select(child=>
        {
            var size=GetElementSize(child,availableWidth,availableHeight);
            return (horizontal?size.Width:size.Height)*GetScale(child);
        }).ToArray();
        var ranges=layout.ListWraps?LocalListWrapping.Split(basis,mainCapacity,spacing):children.Length==0?[]:new[]{(0,children.Length)};
        var sizes=new Size[children.Length];
        var positions=new Point[children.Length];
        var lineMain=new double[ranges.Length];
        var lineCross=new double[ranges.Length];
        for(var line=0;line<ranges.Length;line++)
        {
            var (start,count)=ranges[line];
            var items=children[start..(start+count)];
            var fitted=GetListSizes(items,layout,availableWidth,availableHeight);
            fitted.CopyTo(sizes,start);
            lineCross[line]=items.Select((child,index)=>(horizontal?fitted[index].Height:fitted[index].Width)*GetScale(child)).Max();
        }
        if(crossFlex=="Fill" && ranges.Length>0)
        {
            var free=Math.Max(0,crossCapacity-lineCross.Sum()-spacing*Math.Max(0,ranges.Length-1));
            for(var line=0;line<ranges.Length;line++)
            {
                lineCross[line]+=free/ranges.Length;
                var (start,count)=ranges[line];
                for(var index=start;index<start+count;index++)
                {
                    if(GetItemLineAlignment(children[index],layout,"Stretch")!="Stretch")continue;
                    var size=sizes[index];
                    var cross=Math.Max(1,lineCross[line]/GetScale(children[index]));
                    sizes[index]=horizontal?ApplyLayoutConstraints(children[index],size.Width,cross,availableWidth,availableHeight)
                        :ApplyLayoutConstraints(children[index],cross,size.Height,availableWidth,availableHeight);
                    lineCross[line]=Math.Max(lineCross[line],(horizontal?sizes[index].Height:sizes[index].Width)*GetScale(children[index]));
                }
            }
        }
        for(var line=0;line<ranges.Length;line++)
        {
            var (start,count)=ranges[line];
            lineMain[line]=Enumerable.Range(start,count).Sum(index=>(horizontal?sizes[index].Width:sizes[index].Height)*GetScale(children[index]));
        }
        var crossPlan=LocalListFlexDistribution.Position(crossFlex,crossCapacity,lineCross.Sum(),ranges.Length,spacing,crossAlignment);
        var crossCursor=crossPlan.Leading;
        var contentMain=0d;
        for(var line=0;line<ranges.Length;line++)
        {
            var (start,count)=ranges[line];
            var mainPlan=LocalListFlexDistribution.Position(mainFlex,mainCapacity,lineMain[line],count,spacing,mainAlignment);
            contentMain=Math.Max(contentMain,mainPlan.Content);
            var mainCursor=mainPlan.Leading;
            for(var index=start;index<start+count;index++)
            {
                var size=sizes[index];
                var scale=GetScale(children[index]);
                var cross=(horizontal?size.Height:size.Width)*scale;
                var crossPosition=crossCursor+AlignmentOffset(lineCross[line],cross,GetItemLineAlignment(children[index],layout,crossFlex=="Fill"?"Stretch":crossAlignment));
                positions[index]=horizontal?new Point(mainCursor,crossPosition):new Point(crossPosition,mainCursor);
                mainCursor+=(horizontal?size.Width:size.Height)*scale+mainPlan.Spacing;
            }
            crossCursor+=lineCross[line]+crossPlan.Spacing;
        }
        return new WrappedListPlan(sizes,positions,horizontal?new Size(contentMain,crossPlan.Content):new Size(crossPlan.Content,contentMain));
    }

    private static Size[] GetListSizes(SceneNode[] children, SceneNode layout, double availableWidth, double availableHeight)
    {
        var sizes = children.Select(node => GetElementSize(node, availableWidth, availableHeight)).ToArray();
        if (sizes.Length == 0) return sizes;
        var horizontal = layout.LayoutDirection == "Horizontal";
        var capacity = horizontal ? availableWidth : availableHeight;
        if((horizontal?layout.HorizontalFlex:layout.VerticalFlex)=="Fill")
        {
            var defaults=Enumerable.Range(0,children.Length).Where(index=>!children[index].Children.Any(child=>child.Type=="UIFlexItem")).ToArray();
            if(defaults.Length>0)
            {
                var fixedBasis=Enumerable.Range(0,children.Length).Where(index=>children[index].Children.Any(child=>child.Type=="UIFlexItem"))
                    .Sum(index=>(horizontal?sizes[index].Width:sizes[index].Height)*GetScale(children[index]));
                var equal=Math.Max(0,capacity-fixedBasis-GetListSpacing(layout,availableWidth,availableHeight)*Math.Max(0,children.Length-1))/defaults.Length;
                foreach(var index in defaults)
                {
                    var dimension=Math.Max(1,equal/GetScale(children[index]));
                    sizes[index]=horizontal?ApplyLayoutConstraints(children[index],dimension,sizes[index].Height,availableWidth,availableHeight)
                        :ApplyLayoutConstraints(children[index],sizes[index].Width,dimension,availableWidth,availableHeight);
                }
            }
        }
        var occupied = children.Select((node, index) => (horizontal ? sizes[index].Width : sizes[index].Height) * GetScale(node)).Sum()
            + GetListSpacing(layout, availableWidth, availableHeight) * (sizes.Length - 1);
        var free = capacity - occupied;
        if (Math.Abs(free) > .001)
        {
            var weights = children.Select(node =>
            {
                var flex = node.Children.FirstOrDefault(child => child.Type == "UIFlexItem");
                if (flex is null) return 0d;
                return flex.FlexMode switch
                {
                    "Fill" => 1d,
                    "Grow" when free > 0 => 1d,
                    "Shrink" when free < 0 => 1d,
                    "Custom" when free > 0 && float.IsFinite(flex.GrowRatio) => Math.Max(0, flex.GrowRatio),
                    "Custom" when free < 0 && float.IsFinite(flex.ShrinkRatio) => Math.Max(0, flex.ShrinkRatio),
                    _ => 0d
                };
            }).ToArray();
            var totalWeight = weights.Sum();
            if (totalWeight > 0)
            {
                var adjustments = new double[sizes.Length];
                if (free < 0)
                {
                    var remaining = -free;
                    var capacities = children.Select((node, index) =>
                    {
                        var minimum = node.Children.FirstOrDefault(child => child.Type == "UISizeConstraint")?.MinSize;
                        var limit = minimum is { Length: >= 2 } ? minimum[horizontal ? 0 : 1] : 1;
                        if (!double.IsFinite(limit)) limit = 1;
                        return Math.Max(0, ((horizontal ? sizes[index].Width : sizes[index].Height) - Math.Max(1, limit)) * GetScale(node));
                    }).ToArray();
                    for (var round = 0; round < sizes.Length && remaining > .001; round++)
                    {
                        var active = Enumerable.Range(0, sizes.Length)
                            .Where(index => weights[index] > 0 && adjustments[index] < capacities[index] - .001).ToArray();
                        var activeWeight = active.Sum(index => weights[index]);
                        if (activeWeight <= 0) break;
                        var consumed = 0d;
                        foreach (var index in active)
                        {
                            var shrink = Math.Min(remaining * weights[index] / activeWeight, capacities[index] - adjustments[index]);
                            adjustments[index] += shrink;
                            consumed += shrink;
                        }
                        if (consumed <= .001) break;
                        remaining -= consumed;
                    }
                }
                for (var index = 0; index < sizes.Length; index++)
                {
                    if (weights[index] <= 0) continue;
                    var scale = GetScale(children[index]);
                    var basis = horizontal ? sizes[index].Width : sizes[index].Height;
                    var deltaPixels = free < 0 ? -adjustments[index] : free * weights[index] / totalWeight;
                    var next = Math.Max(1, basis + deltaPixels / scale);
                    sizes[index] = horizontal
                        ? ApplyLayoutConstraints(children[index], next, sizes[index].Height, availableWidth, availableHeight)
                        : ApplyLayoutConstraints(children[index], sizes[index].Width, next, availableWidth, availableHeight);
                }
            }
        }
        var lineCross = children.Select((node, index) => (horizontal ? sizes[index].Height : sizes[index].Width) * GetScale(node)).Max();
        for (var index = 0; index < sizes.Length; index++)
        {
            if (GetItemLineAlignment(children[index],layout,horizontal ? layout.VerticalAlignment : layout.HorizontalAlignment) != "Stretch") continue;
            var stretched = Math.Max(1, lineCross / GetScale(children[index]));
            sizes[index] = horizontal
                ? ApplyLayoutConstraints(children[index], sizes[index].Width, stretched, availableWidth, availableHeight)
                : ApplyLayoutConstraints(children[index], stretched, sizes[index].Height, availableWidth, availableHeight);
        }
        return sizes;
    }

    private static Size ApplySizeConstraint(SceneNode node, double width, double height)
    {
        var constraint = node.Children.FirstOrDefault(child => child.Type == "UISizeConstraint");
        if (constraint is null) return new Size(width, height);
        var min = constraint.MinSize;
        var max = constraint.MaxSize;
        if (min.Length < 2 || max.Length < 2) return new Size(width, height);
        var constrained=LocalUISizeConstraintGeometry.Clamp(width,height,min,max); return new Size(constrained.Width,constrained.Height);
    }

    public static bool IsLocalImageLoaded(GameProject project,SceneNode image)=>
        image.Type is ("ImageLabel" or "ImageButton") && (image.LocalGuiImageFrame is {Valid:true}||LoadImage(project,image.Asset) is BitmapSource {PixelWidth:>0,PixelHeight:>0});

    private static ImageSource? LoadImage(GameProject project, string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return null;
        try
        {
            var path = GameProjectStore.GetSafeAssetFilePathInAssets(project, LocalImageAdornmentAsset.LocalPath(relativePath)??relativePath);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            using var cached = LocalContentAssetCache.OpenCached(project, path);
            if (cached is not null) image.StreamSource = cached;
            else image.UriSource = new Uri(path, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    private static Brush BrushFrom(string value, Brush fallback)
    {
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(value);
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
        catch (Exception exception) when (exception is FormatException or NotSupportedException or InvalidOperationException or ArgumentException)
        {
            return fallback;
        }
    }

    private static Brush GradientBrush(SceneNode gradient, Color baseColor)
    {
        var colors = EffectiveGradientColors(gradient);
        var transparencies = EffectiveGradientTransparency(gradient);
        var angle = gradient.GradientRotation * Math.PI / 180;
        var dx = Math.Cos(angle) * .5 / Math.Max(.001, gradient.GradientScale);
        var dy = Math.Sin(angle) * .5 / Math.Max(.001, gradient.GradientScale);
        var offset = gradient.GradientOffset is { Length: >= 2 } ? gradient.GradientOffset : [0f, 0f];
        var stops = new GradientStopCollection();
        foreach (var time in colors.Select(point => point.Time).Concat(transparencies.Select(point => point.Time)).Distinct().Order())
        {
            var color = Multiply(baseColor, ParticleSequenceService.SampleColor(colors, gradient.StartColor, time));
            color = WithTransparency(color, ParticleSequenceService.SampleNumber(transparencies, 0, time, 0));
            stops.Add(new GradientStop(color, time));
        }
        GradientBrush brush = gradient.GradientType is "Radial" or "Elliptical"
            ? new RadialGradientBrush(stops)
            {
                Center = new System.Windows.Point(.5 + offset[0], .5 + offset[1]),
                GradientOrigin = new System.Windows.Point(.5 + offset[0], .5 + offset[1]),
                RadiusX = .5 / Math.Max(.001, gradient.GradientScale),
                RadiusY = gradient.GradientType == "Elliptical" ? .35 / Math.Max(.001, gradient.GradientScale) : .5 / Math.Max(.001, gradient.GradientScale)
            }
            : new LinearGradientBrush(stops,
                new System.Windows.Point(.5 - dx + offset[0], .5 - dy + offset[1]),
                new System.Windows.Point(.5 + dx + offset[0], .5 + dy + offset[1]));
        brush.SpreadMethod = gradient.GradientTileMode switch
        {
            "Repeat" => GradientSpreadMethod.Repeat,
            "Mirror" => GradientSpreadMethod.Reflect,
            _ => GradientSpreadMethod.Pad
        };
        brush.Freeze();
        return brush;
    }

    private static IReadOnlyList<ParticleColorKeypoint> EffectiveGradientColors(SceneNode gradient) =>
        gradient.ColorSequence.Count >= 2 ? gradient.ColorSequence : [new(0, gradient.StartColor), new(1, gradient.EndColor)];

    private static IReadOnlyList<ParticleNumberKeypoint> EffectiveGradientTransparency(SceneNode gradient) =>
        gradient.TransparencySequence.Count >= 2 ? gradient.TransparencySequence : [new(0, gradient.Transparency), new(1, gradient.Transparency)];

    private static Brush BackgroundFor(SceneNode node)
    {
        var gradient = ActiveGradient(node);
        var baseColor = WithTransparency(ColorFrom(node.Color, Colors.Transparent), node.BackgroundTransparency);
        return gradient is null ? new SolidColorBrush(baseColor) : GradientBrush(gradient, baseColor);
    }

    private static Brush ForegroundFor(SceneNode node)
    {
        var gradient = ActiveGradient(node);
        var baseColor = WithTransparency(ColorFrom(node.TextColor, Colors.White), node.TextTransparency);
        return gradient is null ? new SolidColorBrush(baseColor) : GradientBrush(gradient, baseColor);
    }

    private static Color WithTransparency(Color color, float transparency) =>
        Color.FromArgb((byte)Math.Round(color.A * (1 - Math.Clamp(transparency, 0, 1))), color.R, color.G, color.B);

    private static SceneNode? ActiveGradient(SceneNode node) =>
        node.Type is "Frame" or "TextLabel" or "TextButton" or "ImageLabel" or "ImageButton" or "CanvasGroup" or "UICanvasGroup"
            ? node.Children.FirstOrDefault(child => child.Type == "UIGradient" && child.Enabled)
            : null;

    private static Color Multiply(Color first, Color second)
    {
        static byte Scale(byte a, byte b) => (byte)((a * b + 127) / 255);
        return Color.FromArgb(Scale(first.A, second.A), Scale(first.R, second.R),
            Scale(first.G, second.G), Scale(first.B, second.B));
    }

    private static ImageSource? ImageFor(SceneNode node, GameProject project, string? assetOverride = null)
    {
        ImageSource? source=null;
        if(assetOverride is null&&node.LocalGuiImageFrame is {Valid:true} dynamicImage)
        {
            var frame=BitmapSource.Create(dynamicImage.Width,dynamicImage.Height,96,96,PixelFormats.Bgra32,null,dynamicImage.ToBgra(),dynamicImage.Width*4);
            frame.Freeze();source=frame;
        }
        if(source is null&&assetOverride is null&&node.Type=="ImageLabel"&&node.Children.FirstOrDefault(n=>n.Type=="AnimationPlayer"&&n.Enabled) is {} player)
        {
            var state=player.LocalAnimationPlayback;
            var clip=state?.Clip??(state is null?LocalGifAnimation.Load(project,player.LocalAnimationPlayer?.Uri??string.Empty):null);
            if(clip is not null&&clip.Frames.Length>0)
            {
                var index=state?.FrameIndex??0;
                var frame=BitmapSource.Create(clip.Width,clip.Height,96,96,PixelFormats.Bgra32,null,clip.Frames[index].Bgra,clip.Width*4);
                frame.Freeze();source=frame;
            }
        }
        source??=LoadImage(project,assetOverride??node.Asset);
        if (source is not BitmapSource image) return source;
        var gradient = ActiveGradient(node);
        var baseColor = ColorFrom(node.ImageColor3, Colors.White);
        baseColor = WithTransparency(baseColor, node.ImageTransparency);
        if (gradient is null && baseColor == Colors.White) return source;
        var width = image.PixelWidth;
        var height = image.PixelHeight;
        if (width <= 0 || height <= 0 || (long)width * height * 4 > 256L * 1024 * 1024) return source;
        var bitmap = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        var stride = width * 4;
        var pixels = new byte[stride * height];
        bitmap.CopyPixels(pixels, stride, 0);
        var colors = gradient is null ? null : EffectiveGradientColors(gradient);
        var transparencies = gradient is null ? null : EffectiveGradientTransparency(gradient);
        var gradientOffset = gradient?.GradientOffset is { Length: >= 2 } configuredOffset ? configuredOffset : [0f, 0f];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var offset = y * stride + x * 4;
            var u = (x + .5) / width - .5 - gradientOffset[0];
            var v = (y + .5) / height - .5 - gradientOffset[1];
            var t = GradientParameter(gradient, u, v);
            var gradientColor = colors is null ? Colors.White : ParticleSequenceService.SampleColor(colors, gradient!.StartColor, (float)t);
            var gradientTransparency = transparencies is null ? 0 : ParticleSequenceService.SampleNumber(transparencies, 0, (float)t, 0);
            gradientColor = WithTransparency(gradientColor, gradientTransparency);
            static byte Tint(byte pixel, byte baseChannel, double gradientChannel) =>
                (byte)Math.Clamp(Math.Round(pixel * baseChannel * gradientChannel / 65025), 0, 255);
            pixels[offset] = Tint(pixels[offset], baseColor.B, gradientColor.B);
            pixels[offset + 1] = Tint(pixels[offset + 1], baseColor.G, gradientColor.G);
            pixels[offset + 2] = Tint(pixels[offset + 2], baseColor.R, gradientColor.R);
            pixels[offset + 3] = Tint(pixels[offset + 3], baseColor.A, gradientColor.A);
        }
        var tinted = BitmapSource.Create(width, height, image.DpiX, image.DpiY, PixelFormats.Bgra32, null, pixels, stride);
        tinted.Freeze();
        return tinted;
    }

    private static double GradientParameter(SceneNode? gradient, double u, double v)
    {
        if (gradient is null) return .5;
        double parameter;
        if (gradient.GradientType is "Radial" or "Elliptical")
        {
            var yScale = gradient.GradientType == "Elliptical" ? 1.4 : 1;
            parameter = Math.Sqrt(u * u + v * v * yScale * yScale) * 2 * gradient.GradientScale;
        }
        else if (gradient.GradientType == "Conical")
        {
            parameter = (Math.Atan2(v, u) + Math.PI) / (2 * Math.PI) * gradient.GradientScale;
        }
        else
        {
            var angle = gradient.GradientRotation * Math.PI / 180;
            parameter = (u * Math.Cos(angle) + v * Math.Sin(angle)) * gradient.GradientScale + .5;
        }
        return gradient.GradientTileMode switch
        {
            "Repeat" => parameter - Math.Floor(parameter),
            "Mirror" => (parameter - 2 * Math.Floor(parameter / 2)) is var mirrored && mirrored > 1 ? 2 - mirrored : mirrored,
            _ => Math.Clamp(parameter, 0, 1)
        };
    }

    private static ImageSource? ImageRectFor(SceneNode node, GameProject project, string? assetOverride = null)
    {
        if (node.ImageRectSize is not { Length: >= 2 } size || size[0] <= 0 || size[1] <= 0) return ImageFor(node, project, assetOverride);
        var image = ImageFor(node, project, assetOverride);
        if (image is not BitmapSource source || source.PixelWidth <= 0 || source.PixelHeight <= 0) return image;
        var offset = node.ImageRectOffset is { Length: >= 2 } value ? value : [0f, 0f];
        var x = Math.Clamp((int)MathF.Floor(Math.Max(0f, offset[0])), 0, source.PixelWidth - 1);
        var y = Math.Clamp((int)MathF.Floor(Math.Max(0f, offset[1])), 0, source.PixelHeight - 1);
        var width = Math.Clamp((int)MathF.Floor(size[0]), 1, source.PixelWidth - x);
        var height = Math.Clamp((int)MathF.Floor(size[1]), 1, source.PixelHeight - y);
        var cropped = new CroppedBitmap(source, new Int32Rect(x, y, width, height));
        if (cropped.CanFreeze) cropped.Freeze();
        return cropped;
    }

    private static Color ColorFrom(string value, Color fallback)
    {
        try { return (Color)ColorConverter.ConvertFromString(value); }
        catch (Exception exception) when (exception is FormatException or NotSupportedException or InvalidOperationException or ArgumentException) { return fallback; }
    }
}

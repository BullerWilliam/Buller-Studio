using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalPageLayout
{
    public static SceneNode[] Pages(SceneNode parent,string sortOrder)
    {
        var pages=parent.Children.Where(node=>node.Visible && node.Type is ("Frame" or "CanvasGroup" or "UICanvasGroup" or "ScrollingFrame" or "ViewportFrame" or "VideoFrame" or "ImageLabel" or "ImageButton" or "TextLabel" or "TextButton" or "TextBox"));
        return sortOrder=="Name"?pages.OrderBy(node=>node.Name,StringComparer.Ordinal).ToArray():pages.OrderBy(node=>node.LayoutOrder).ToArray();
    }

    public static int WrapZeroBased(double index,int count)
    {
        if(count<=0)return 0;
        var remainder=index%count;
        if(remainder<0)remainder+=count;
        return (int)remainder+1;
    }

    public static int NormalizeIndex(int index,int count,bool circular)=>count<=0?0:circular?WrapZeroBased((long)index-1,count):Math.Clamp(index,1,count);
}

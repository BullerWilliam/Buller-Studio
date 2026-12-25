namespace BullerStudio.Services;

public static class LocalAspectRatioGeometry
{
    public static (double Width, double Height) Fit(double width,double height,double parentWidth,double parentHeight,double ratio,string aspectType,string dominantAxis)
    {
        if (!double.IsFinite(ratio) || ratio <= 0) return (width,height);
        var maxWidth=Math.Max(1,aspectType=="ScaleWithParentSize"?parentWidth:width);
        var maxHeight=Math.Max(1,aspectType=="ScaleWithParentSize"?parentHeight:height);
        if (dominantAxis=="Height")
        {
            height=maxHeight; width=height*ratio;
            if(width>maxWidth){width=maxWidth;height=width/ratio;}
        }
        else
        {
            width=maxWidth; height=width/ratio;
            if(height>maxHeight){height=maxHeight;width=height*ratio;}
        }
        return (width,height);
    }
}

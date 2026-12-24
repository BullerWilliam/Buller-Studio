using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalTextStrokeStyle
{
    public static SceneNode? CreateRenderStroke(SceneNode text)
    {
        if(text.Type is not ("TextLabel" or "TextButton" or "TextBox")||!float.IsFinite(text.GuiTextStrokeTransparency)
            ||text.GuiTextStrokeTransparency>=1)return null;
        return new SceneNode
        {
            Type="UIStroke",
            Name="LocalTextStroke",
            StrokeApplyMode="Contextual",
            StrokeColor=text.GuiTextStrokeColor3,
            Transparency=(float)Math.Pow(Math.Clamp(text.GuiTextStrokeTransparency,0,1),4),
            StrokeThickness=2,
            StrokeLineJoinMode="Round",
            ZIndex=int.MinValue,
            Enabled=true
        };
    }
}

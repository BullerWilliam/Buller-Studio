using BullerStudio.Services;
using System.Windows.Controls;
using System.Windows.Input;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var root=new Grid();
        var game=new Grid {Cursor=Cursors.Arrow,ForceCursor=false};
        var child=new Button {Cursor=Cursors.Hand};
        var controls=new Button {Cursor=Cursors.Cross};
        root.Children.Add(game);
        root.Children.Add(controls);
        game.Children.Add(child);
        GuiRenderService.SetLocalMouseIconVisibility(game,false,Cursors.Arrow,false);
        if(game.Cursor!=Cursors.None || !game.ForceCursor || child.Cursor!=Cursors.Hand || controls.Cursor!=Cursors.Cross)
            throw new Exception("Mouse icon hiding was not confined to the game surface.");
        GuiRenderService.SetLocalMouseIconVisibility(game,true,Cursors.Arrow,false);
        if(game.Cursor!=Cursors.Arrow || game.ForceCursor || child.Cursor!=Cursors.Hand || controls.Cursor!=Cursors.Cross)
            throw new Exception("Original cursor presentation not restored.");
        Console.WriteLine("LOCAL_MOUSE_ICON_VISUAL_OK");
    }
}

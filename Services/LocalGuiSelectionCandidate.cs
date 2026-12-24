using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed record LocalGuiSelectionCandidate(SceneNode Node,double X,double Y,double Width,double Height)
{
    public bool Valid=>double.IsFinite(X)&&double.IsFinite(Y)&&double.IsFinite(Width)&&double.IsFinite(Height)&&Width>0&&Height>0;
    public static bool Selectable(SceneNode node)=>node.GuiSelectable??(node.Type is "TextButton" or "ImageButton" or "TextBox");
    public static LocalGuiSelectionCandidate? Directional(LocalGuiSelectionCandidate from,IEnumerable<LocalGuiSelectionCandidate> candidates,string direction)
    {
        double Score(LocalGuiSelectionCandidate target)
        {
            var dx=(target.X+target.Width/2)-(from.X+from.Width/2);
            var dy=(target.Y+target.Height/2)-(from.Y+from.Height/2);
            var primary=direction switch {"Left"=>-dx,"Right"=>dx,"Up"=>-dy,"Down"=>dy,_=>0};
            if(primary<=.5)return double.PositiveInfinity;
            var cross=Math.Abs(direction is "Left" or "Right"?dy:dx);
            return Math.Sqrt(dx*dx+dy*dy)+cross*2;
        }
        return candidates.Where(candidate=>candidate.Valid&&!ReferenceEquals(candidate.Node,from.Node)&&Selectable(candidate.Node)&&candidate.Node.GuiInteractable)
            .Select(candidate=>(Candidate:candidate,Score:Score(candidate))).Where(candidate=>double.IsFinite(candidate.Score)).OrderBy(candidate=>candidate.Score).Select(candidate=>candidate.Candidate).FirstOrDefault();
    }
}

using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed record LocalGuiSelectionCandidate(SceneNode Node,double X,double Y,double Width,double Height)
{
    public bool Valid=>double.IsFinite(X)&&double.IsFinite(Y)&&double.IsFinite(Width)&&double.IsFinite(Height)&&Width>0&&Height>0;
    public static readonly string[] DirectionMembers=["NextSelectionUp","NextSelectionDown","NextSelectionLeft","NextSelectionRight"];
    public static string? DirectionMember(string name)=>DirectionMembers.FirstOrDefault(member=>member.Equals(name,StringComparison.OrdinalIgnoreCase));
    public static bool ReferenceType(SceneNode node)=>node.Type is "Frame" or "CanvasGroup" or "UICanvasGroup" or "ScrollingFrame" or "ViewportFrame" or "VideoFrame" or "ImageLabel" or "ImageButton" or "TextLabel" or "TextButton" or "TextBox" or "TextChannelWindow" or "InputActionLabel";
    public static readonly string[] GroupBehaviors=["SelectionBehaviorUp","SelectionBehaviorDown","SelectionBehaviorLeft","SelectionBehaviorRight"];
    public static bool GroupType(SceneNode node)=>node.Type=="ScreenGui"||ReferenceType(node);
    public static string? GroupBehaviorMember(string name)=>GroupBehaviors.FirstOrDefault(member=>member.Equals(name,StringComparison.OrdinalIgnoreCase));
    public static string GroupBehavior(SceneNode node,string member)=>node.GuiSelectionStops?.Contains(member)==true?"Stop":"Escape";
    public static void SetGroupBehavior(SceneNode node,string member,string behavior)
    {
        if(behavior=="Stop")(node.GuiSelectionStops??=new()).Add(member);
        else node.GuiSelectionStops?.Remove(member);
    }
    public static LocalGuiSelectionCandidate? DirectionalWithinGroups(LocalGuiSelectionCandidate from,IEnumerable<LocalGuiSelectionCandidate> candidates,string direction,Func<SceneNode,SceneNode?> parent)
    {
        bool Inside(SceneNode node,SceneNode group)
        {
            for(SceneNode? current=node;current is not null;current=parent(current))
                if(ReferenceEquals(current,group))return true;
            return false;
        }
        var groups=new List<SceneNode>();
        for(SceneNode? current=from.Node;current is not null;current=parent(current))
            if(GroupType(current)&&current.GuiSelectionGroup)groups.Add(current);
        var all=candidates.ToArray();
        var member="SelectionBehavior"+direction;
        if(from.Node.GuiDirectionLinks?.ContainsKey("NextSelection"+direction)==true)
        {
            var linked=Directional(from,all,direction);
            return linked is not null&&groups.All(group=>GroupBehavior(group,member)!="Stop"||Inside(linked.Node,group))?linked:null;
        }
        foreach(var group in groups)
        {
            if(Directional(from,all.Where(candidate=>Inside(candidate.Node,group)),direction) is {} target)return target;
            if(GroupBehavior(group,member)=="Stop")return null;
        }
        return Directional(from,all,direction);
    }
    public static bool Selectable(SceneNode node)=>node.GuiSelectable??(node.Type is "TextButton" or "ImageButton" or "TextBox");
    public static LocalGuiSelectionCandidate? Directional(LocalGuiSelectionCandidate from,IEnumerable<LocalGuiSelectionCandidate> candidates,string direction)
    {
        if(from.Node.GuiDirectionLinks?.TryGetValue("NextSelection"+direction,out var explicitId)==true)
            return candidates.FirstOrDefault(candidate=>candidate.Valid&&candidate.Node.Id==explicitId&&Selectable(candidate.Node)&&candidate.Node.GuiInteractable);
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

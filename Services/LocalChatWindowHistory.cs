using BullerStudio.Models;
using System.Text;

namespace BullerStudio.Services;

public static class LocalChatWindowHistory
{
    public const int PerChannelLimit=100;
    public const int TotalLimit=1000;
    private static long nextSequence;
    public static IReadOnlyList<LocalChatRow> Rows(GameProject project,SceneNode window)
    {
        if(window.Type!="TextChannelWindow"||window.LocalChatWindow is not {TargetId.Length:>0} data)return [];
        var channel=GameProjectStore.Flatten(project.TextChatService.Children).FirstOrDefault(n=>n.Id==data.TargetId&&n.Type=="TextChannel");
        return channel?.LocalChatHistory?.ToArray()??[];
    }
    public static string[] Record(GameProject project,SceneNode channel,string sender,string text)
    {
        var channels=GameProjectStore.Flatten(project.TextChatService.Children).Where(n=>n.Type=="TextChannel").ToArray();
        if(!channels.Any(n=>ReferenceEquals(n,channel)))return [];
        if(Encoding.UTF8.GetByteCount(text)>4096)return [];
        if(sender.Length>128)sender=string.Concat(sender.EnumerateRunes().Take(64).Select(r=>r.ToString()));
        var history=channel.LocalChatHistory??=new List<LocalChatRow>();
        history.Add(new(sender,text,System.Threading.Interlocked.Increment(ref nextSequence)));
        if(history.Count>PerChannelLimit)history.RemoveRange(0,history.Count-PerChannelLimit);
        var changed=new HashSet<string>{channel.Id};
        var count=channels.Sum(n=>n.LocalChatHistory?.Count??0);
        while(count>TotalLimit)
        {
            var oldest=channels.Where(n=>n.LocalChatHistory is {Count:>0}).MinBy(n=>n.LocalChatHistory![0].Sequence);
            if(oldest is null)break;
            oldest.LocalChatHistory!.RemoveAt(0);changed.Add(oldest.Id);count--;
            if(oldest.LocalChatHistory.Count==0)oldest.LocalChatHistory=null;
        }
        return changed.ToArray();
    }
}

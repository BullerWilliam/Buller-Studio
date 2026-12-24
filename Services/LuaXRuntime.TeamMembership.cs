using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalTeamMember(Table Player, SceneNode Team, Table TeamInstance);
    private Dictionary<string, LocalTeamMember> localTeamMembership = new(StringComparer.Ordinal);

    private Table CreateTeamMembershipSignal(SceneNode team, Table instance, string eventName)
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(signal, args);
            if (!IsLiveInstance(team, instance) || !project.Teams.Children.Contains(team)
                || currentGameScript is not { } owner || args.Count != index + 1 || args[index].Type != DataType.Function)
                return DynValue.Nil;
            var key = RemoteSignalKey(team.Id, eventName);
            var connectionTable = new Table(script);
            runtimeTypeTags.Add(connectionTable, new LuaXTypeTag("RBXScriptConnection"));
            var connection = new BindableConnection(owner, args[index], connectionTable);
            connectionTable.Set("Connected", DynValue.NewBoolean(true));
            connectionTable.Set("Disconnect", DynValue.NewCallback((_, _) =>
            {
                connection.Disconnect();
                if (bindableEventCallbacks.TryGetValue(key, out var current)) current.Remove(connection);
                return DynValue.Nil;
            }));
            if (!bindableEventCallbacks.TryGetValue(key, out var callbacks)) bindableEventCallbacks[key] = callbacks = [];
            callbacks.Add(connection);
            return DynValue.NewTable(connectionTable);
        }));
        signal.ReadOnly = true;
        return signal;
    }

    private Dictionary<string, LocalTeamMember> CaptureLocalTeamMembership()
    {
        var teams = new Dictionary<string, (SceneNode Team, Table Instance)>(StringComparer.Ordinal);
        foreach (var team in project.Teams.Children)
            if (team.Type == "Team" && instances.TryGetValue(team.Id, out var teamInstance))
                teams.TryAdd(team.Id, (team, teamInstance));
        var result = new Dictionary<string, LocalTeamMember>(StringComparer.Ordinal);
        foreach (var player in project.Players.Children)
            if (player.Type == "Player" && !string.IsNullOrEmpty(player.Team) && instances.TryGetValue(player.Id, out var playerInstance)
                && teams.TryGetValue(player.Team, out var team))
                result.TryAdd(player.Id, new LocalTeamMember(playerInstance, team.Team, team.Instance));
        return result;
    }

    private static bool SameLocalTeamMembership(LocalTeamMember first, LocalTeamMember second) =>
        ReferenceEquals(first.Player, second.Player) && ReferenceEquals(first.TeamInstance, second.TeamInstance);

    private void RefreshLocalTeamMembership(bool emit = true)
    {
        var previous = localTeamMembership;
        var current = CaptureLocalTeamMembership();
        localTeamMembership = current;
        if (!emit) return;
        foreach (var (playerId, member) in previous)
            if (!current.TryGetValue(playerId, out var next) || !SameLocalTeamMembership(member, next))
                QueueLocalTeamMembershipEvent(member, "PlayerRemoved");
        foreach (var (playerId, member) in current)
            if (!previous.TryGetValue(playerId, out var old) || !SameLocalTeamMembership(old, member))
                QueueLocalTeamMembershipEvent(member, "PlayerAdded");
    }

    private void QueueLocalTeamMembershipEvent(LocalTeamMember member, string eventName)
    {
        if (!IsLiveInstance(member.Team, member.TeamInstance) || !project.Teams.Children.Contains(member.Team)
            || !bindableEventCallbacks.TryGetValue(RemoteSignalKey(member.Team.Id, eventName), out var listeners)) return;
        foreach (var connection in listeners.ToArray())
        {
            if (!connection.Connected || !IsTaskOwnerActive(connection.Owner)) continue;
            scheduledTasks.Add(new ScheduledTask(connection.Owner, script.CreateCoroutine(connection.Function),
                [DynValue.NewTable(member.Player)], 0, true) { SourceConnection = connection });
        }
    }
}

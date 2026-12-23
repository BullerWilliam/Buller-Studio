"""Non-invoking direct public own member slot probe on disposable instances."""

from collections import Counter
import json
import re

from runtime_surface import IDENT, EXCLUDED_MEMBER_TAGS, inventory
from instance_constructor_probe import eligible_inventory


OWNER_FAILURES = {"constructor_error", "constructor_nil", "constructor_non_table", "identity_mismatch", "reused_handle",
                  "attached_or_unverified", "cleanup_unavailable", "cleanup_error"}
KIND_STATUSES = {"Function": {"function", "wrong_type"},
                 "Event": {"event_signal", "event_shape_only", "event_tag_without_connect", "wrong_type"}}
COMMON_STATUSES = {"nil_raw", "member_lookup_error"}


def eligible_members(api_bytes):
    inventory(api_bytes)
    eligible = eligible_inventory(api_bytes)
    result = {}
    for owner in json.loads(api_bytes)["Classes"]:
        if owner["Name"] not in eligible:
            continue
        for member in owner.get("Members", []):
            kind = member.get("MemberType")
            if kind not in KIND_STATUSES or member.get("Security") != "None" or EXCLUDED_MEMBER_TAGS.intersection(member.get("Tags", [])):
                continue
            name = member.get("Name")
            if not isinstance(name, str) or not re.fullmatch(IDENT, name):
                raise ValueError(f"invalid member on {owner['Name']}")
            key = owner["Name"] + "." + name
            if key in result:
                raise ValueError(f"duplicate instance member: {key}")
            result[key] = kind
    return dict(sorted(result.items()))


def fixture_source(expected):
    groups = {}
    for key, kind in sorted(expected.items()):
        if not re.fullmatch(rf"{IDENT}\.{IDENT}", key) or kind not in KIND_STATUSES:
            raise ValueError(f"invalid instance member: {key}")
        owner, member = key.split(".")
        groups.setdefault(owner, []).append("{" + json.dumps(member) + "," + json.dumps(kind) + "}")
    if not groups:
        raise ValueError("empty instance member inventory")
    entries = ",\n".join("{" + json.dumps(owner) + ",{" + ",".join(members) + "}}" for owner, members in groups.items())
    body = "local groups={\n" + entries + "\n}\n" + '''
local constructor=rawget(Instance,"new")
assert(type(constructor)=="function","direct Instance.new unavailable")
local occupied,occupiedIds={},{}
local function reserve(value)
    if type(value)=="table" then
        occupied[value]=true
        local id=rawget(value,"Id")
        if type(id)=="string" then occupiedIds[id]=true end
    end
end
reserve(game)
for _,value in ipairs(game:GetDescendants()) do reserve(value) end
for _,group in ipairs(groups) do
    local owner=group[1]
    local ok,value=pcall(constructor,owner)
    local reason
    local results={}
    if not ok then reason="constructor_error"
    elseif value==nil then reason="constructor_nil"
    elseif type(value)~="table" then reason="constructor_non_table"
    else
        local id=rawget(value,"Id")
        local checked,attached=pcall(function() return game:IsAncestorOf(value) end)
        local destroy=rawget(value,"Destroy")
        if rawget(value,"ClassName")~=owner or typeof(value)~=owner then reason="identity_mismatch"
        elseif type(id)~="string" or #id==0 or occupied[value] or occupiedIds[id] then reason="reused_handle"
        elseif rawget(value,"Parent")~=nil or not checked or attached~=false then reason="attached_or_unverified"
        elseif type(destroy)~="function" then reason="cleanup_unavailable"
        else
            for _,entry in ipairs(group[2]) do
                local member,kind=entry[1],entry[2]
                local access,result=pcall(function()
                    local candidate=rawget(value,member)
                    if candidate==nil then return "nil_raw" end
                    if kind=="Function" then return type(candidate)=="function" and "function" or "wrong_type" end
                    local tagged=typeof(candidate)=="RBXScriptSignal"
                    local shaped=type(candidate)=="table" and type(rawget(candidate,"Connect"))=="function"
                    if tagged then return shaped and "event_signal" or "event_tag_without_connect" end
                    return shaped and "event_shape_only" or "wrong_type"
                end)
                results[member]=access and result or "member_lookup_error"
            end
            if not pcall(destroy,value) then reason="cleanup_error" end
        end
        reserve(value)
    end
    print("INSTANCE_MEMBER_OWNER:"..owner..":"..(reason or "observed"))
    for _,entry in ipairs(group[2]) do
        local member,kind=entry[1],entry[2]
        print("INSTANCE_MEMBER:"..kind..":"..owner.."."..member..":"..(reason or results[member]))
    end
end
'''
    return (
        'using System.Text.Json;\nusing BullerStudio.Models;\nusing BullerStudio.Services;\n'
        'var scene=new GameProject();\nvar lua=new GameScript {Source="""\n'
        + body + '\n"""};\nscene.Scripts.Add(lua);\n'
        'var runtime=new LuaXRuntime(scene, output:Console.WriteLine);\n'
        'var before=JsonSerializer.SerializeToUtf8Bytes(scene,GameProjectStore.JsonOptions);\n'
        'runtime.Run(lua.Id);\n'
        'if (!before.SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(scene,GameProjectStore.JsonOptions)))\n'
        '    throw new Exception("Instance member probe changed the persisted local scene or scripts.");\n'
        'Console.WriteLine("INSTANCE_MEMBER_SCENE_UNCHANGED");\n'
    )


def parse_records(log, expected):
    expected_owners = {key.split(".")[0] for key in expected}
    owners, records = {}, {}
    finished = unchanged = 0
    for line in log.splitlines():
        if line == "Script finished.":
            finished += 1
        if line == "INSTANCE_MEMBER_SCENE_UNCHANGED":
            unchanged += 1
        if line.startswith("INSTANCE_MEMBER_OWNER:"):
            match = re.fullmatch(rf"INSTANCE_MEMBER_OWNER:({IDENT}):({IDENT})", line)
            if not match or match[1] not in expected_owners or match[1] in owners or match[2] not in OWNER_FAILURES | {"observed"}:
                raise ValueError(f"invalid or duplicate instance member owner: {line}")
            owners[match[1]] = match[2]
        if line.startswith("INSTANCE_MEMBER:"):
            match = re.fullmatch(rf"INSTANCE_MEMBER:(Function|Event):({IDENT}\.{IDENT}):({IDENT})", line)
            if not match or expected.get(match[2]) != match[1] or match[2] in records or match[3] not in OWNER_FAILURES | COMMON_STATUSES | KIND_STATUSES[match[1]]:
                raise ValueError(f"invalid, duplicate or wrong-kind instance member: {line}")
            records[match[2]] = match[3]
    if finished != 1 or unchanged != 1 or set(owners) != expected_owners or set(records) != set(expected):
        raise ValueError("incomplete instance member probe")
    for key, status in records.items():
        reason = owners[key.split(".")[0]]
        if (reason != "observed" and status != reason) or (reason == "observed" and status in OWNER_FAILURES):
            raise ValueError(f"owner/member status mismatch at {key}")
    return dict(sorted(owners.items())), dict(sorted(records.items()))


def summarize(expected, owners, records, registered):
    summary = {"owner_count": len(owners), "owner_status_counts": dict(sorted(Counter(owners.values()).items()))}
    for kind, affirmative in (("Function", "function"), ("Event", "event_signal")):
        selected = {key: status for key, status in records.items() if expected[key] == kind}
        statuses = Counter(selected.values())
        summary[kind] = {"count": len(selected), "observed_count": statuses[affirmative],
                         "registered_owner_count": sum(key.split(".")[0] in registered for key in selected),
                         "measured_owner_count": sum(owners[key.split(".")[0]] == "observed" for key in selected),
                         "status_counts": dict(sorted(statuses.items()))}
    return summary

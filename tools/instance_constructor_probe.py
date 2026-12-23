"""Bounded runtime Instance.new identity and direct inheritance presence probe."""

from collections import Counter
import json
import re

from instance_coverage import make_report
from runtime_surface import IDENT


FIELDS = ("constructor", "identity", "attachment", "superclass_isa", "cleanup")
STATUSES = (
    {"table", "nil", "non_table", "error"},
    {"match", "class_mismatch", "tag_mismatch", "isa_mismatch", "isa_error", "not_tested"},
    {"detached", "attached", "lookup_error", "not_tested"},
    {"match", "mismatch", "error", "not_tested"},
    {"called", "error", "skipped_unsafe", "not_applicable"},
)


def eligible_inventory(api_bytes):
    names = make_report(api_bytes, set())["missing_creatable"]
    classes = {entry["Name"]: entry for entry in json.loads(api_bytes)["Classes"]}
    result = {}
    for name in names:
        base = classes[name].get("Superclass")
        if not isinstance(base, str) or base not in classes or not re.fullmatch(IDENT, base) or not re.fullmatch(IDENT, name):
            raise ValueError(f"{name}: invalid or missing direct superclass")
        result[name] = base
    return result


def fixture_source(expected):
    if not expected or any(not re.fullmatch(IDENT, name) or not re.fullmatch(IDENT, base) for name, base in expected.items()):
        raise ValueError("invalid constructor probe inventory")
    entries = ",\n".join("{" + json.dumps(name) + "," + json.dumps(base) + "}" for name, base in sorted(expected.items()))
    body = "local names={\n" + entries + "\n}\n" + '''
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
for _,entry in ipairs(names) do
    local name,base=entry[1],entry[2]
    local ok,value=pcall(constructor,name)
    local construction,identity,attachment,superclass,cleanup="error","not_tested","not_tested","not_tested","not_applicable"
    if ok then
        if value==nil then construction="nil"
        elseif type(value)~="table" then construction="non_table"
        else
            construction="table"
            local classMatches=rawget(value,"ClassName")==name
            local tagMatches=typeof(value)==name
            local isA=rawget(value,"IsA")
            if not classMatches then identity="class_mismatch"
            elseif not tagMatches then identity="tag_mismatch"
            elseif type(isA)~="function" then identity="isa_error"
            else
                local a,selfMatches=pcall(isA,value,name)
                local b,instanceMatches=pcall(isA,value,"Instance")
                local c,baseMatches=pcall(isA,value,base)
                if not a or not b then identity="isa_error"
                else identity=selfMatches==true and instanceMatches==true and "match" or "isa_mismatch" end
                if not c then superclass="error"
                else superclass=baseMatches==true and "match" or "mismatch" end
            end
            local checked,attached=pcall(function() return game:IsAncestorOf(value) end)
            if not checked or type(attached)~="boolean" then attachment="lookup_error"
            else attachment=rawget(value,"Parent")==nil and attached==false and "detached" or "attached" end
            local id=rawget(value,"Id")
            local destroy=rawget(value,"Destroy")
            cleanup="skipped_unsafe"
            if not occupied[value] and not occupiedIds[id] and type(id)=="string" and #id>0
                and classMatches and tagMatches and attachment=="detached" and type(destroy)=="function" then
                local cleaned=pcall(destroy,value)
                cleanup=cleaned and "called" or "error"
            end
            reserve(value)
        end
    end
    print("INSTANCE_CONSTRUCTOR:"..name..":"..construction..":"..identity..":"..attachment..":"..superclass..":"..cleanup)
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
        '    throw new Exception("Constructor probe changed the persisted local scene or scripts.");\n'
        'Console.WriteLine("INSTANCE_CONSTRUCTOR_SCENE_UNCHANGED");\n'
    )


def parse_records(log, expected):
    records = {}
    finished = unchanged = 0
    for line in log.splitlines():
        if line == "Script finished.":
            finished += 1
        if line == "INSTANCE_CONSTRUCTOR_SCENE_UNCHANGED":
            unchanged += 1
        if not line.startswith("INSTANCE_CONSTRUCTOR:"):
            continue
        match = re.fullmatch(rf"INSTANCE_CONSTRUCTOR:({IDENT}):({IDENT}):({IDENT}):({IDENT}):({IDENT}):({IDENT})", line)
        if not match:
            raise ValueError("malformed constructor probe record")
        name, *values = match.groups()
        if name not in expected or name in records or any(value not in allowed for value, allowed in zip(values, STATUSES)):
            raise ValueError(f"invalid, duplicate or unexpected constructor record: {name}")
        construction, identity, attachment, superclass, cleanup = values
        if construction != "table" and values[1:] != ["not_tested", "not_tested", "not_tested", "not_applicable"] or (
            construction == "table" and (identity == "not_tested" or attachment == "not_tested" or cleanup == "not_applicable")
        ):
            raise ValueError(f"inconsistent constructor probe record: {name}")
        if cleanup in {"called", "error"} and (attachment != "detached" or identity in {"class_mismatch", "tag_mismatch"}):
            raise ValueError(f"unsafe cleanup status: {name}")
        records[name] = dict(zip(FIELDS, values))
    if finished != 1 or unchanged != 1 or set(records) != set(expected):
        raise ValueError(f"incomplete constructor probe: {len(records)}/{len(expected)} records, {finished} completion markers, {unchanged} unchanged markers")
    return dict(sorted(records.items()))


def summarize(expected, records, registered):
    eligible_registered = set(expected) & registered
    observed = {name for name, result in records.items() if result["constructor"] == "table" and result["identity"] == "match"
                and result["attachment"] == "detached" and result["cleanup"] == "called"}
    return {
        "count": len(expected),
        "registered_count": len(eligible_registered),
        "registered_names": sorted(eligible_registered),
        "returned_table_count": sum(result["constructor"] == "table" for result in records.values()),
        "observed_count": len(observed),
        "observed_names": sorted(observed),
        "superclass_isa_count": sum(records[name]["superclass_isa"] == "match" for name in observed),
        "registered_not_observed": sorted(eligible_registered - observed),
        "observed_not_registered": sorted(observed - eligible_registered),
        "status_counts": {field: dict(sorted(Counter(result[field] for result in records.values()).items())) for field in FIELDS},
    }

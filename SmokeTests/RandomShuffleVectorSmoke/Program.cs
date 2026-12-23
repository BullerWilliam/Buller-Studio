using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local r=Random.new(2024)
    assert(type(r.Shuffle)=="function" and type(r.NextUnitVector)=="function","Random shuffle/sphere absent")
    local oracle=r:Clone()
    local object={marker=true}
    local a={1,2,3,4,5,6,false,object, label="keep", [100]="hash", [0]="zero", [4.5]="fractional"}
    local b={1,2,3,4,5,6,false,object}
    assert(#a==8)
    local calls=0
    setmetatable(a,{
        __index=function() calls=calls+1; return "fallback" end,
        __newindex=function() calls=calls+1 end,
        __len=function() calls=calls+1; return 100 end
    })
    for i=#b,2,-1 do
        local j=oracle:NextInteger(1,i)
        b[i],b[j]=b[j],b[i]
    end
    assert(select("#",r:Shuffle(a))==0,"shuffle returns no values")
    for i=1,8 do assert(rawget(a,i)==b[i],"Fisher-Yates matches local NextInteger at "..i) end
    assert(rawget(a,"label")=="keep" and rawget(a,100)=="hash" and rawget(a,0)=="zero" and rawget(a,4.5)=="fractional","hash keys untouched")
    assert(calls==0,"metamethods not invoked")
    assert(r:NextNumber()==oracle:NextNumber(),"shuffle exact local draw order")
    local untouched=r:Clone()
    local empty={label="x"}
    local singleton={false,label="y"}
    r:Shuffle(empty)
    r:Shuffle(singleton)
    assert(empty.label=="x" and singleton[1]==false and singleton.label=="y" and r:NextNumber()==untouched:NextNumber(),"zero draw for 0/1 elements")
    local invalid=r:Clone()
    local hole=setmetatable({1,nil,3},{__index=function() calls=calls+1; return 2 end})
    assert(not pcall(r.Shuffle,r,hole) and rawget(hole,1)==1 and rawget(hole,3)==3 and rawget(hole,2)==nil and calls==0,"raw holes rejected atomically")
    local frozen=table.freeze({1,2,3})
    assert(not pcall(r.Shuffle,r,frozen) and frozen[1]==1 and frozen[2]==2 and frozen[3]==3,"frozen rejected")
    assert(not pcall(r.Shuffle,r,Vector3.new(1,2,3)) and not pcall(r.Shuffle,r,nil) and not pcall(r.Shuffle,{},a) and not pcall(r.Shuffle,r,a,1))
    assert(not pcall(r.NextUnitVector,r,1) and not pcall(r.NextUnitVector,{}))
    assert(r:NextNumber()==invalid:NextNumber(),"invalid calls preserve RNG state")
    local sphere=Random.new(12345)
    local sphereClone=sphere:Clone()
    local sx,sy,sz,xx,yy,zz=0,0,0,0,0,0
    for i=1,1024 do
        local v=sphere:NextUnitVector()
        assert(typeof(v)=="Vector3" and v==sphereClone:NextUnitVector(),"typed deterministic spherical sample")
        assert(math.abs(v.Magnitude-1)<1e-5,"unit vector")
        sx=sx+v.X;sy=sy+v.Y;sz=sz+v.Z
        xx=xx+v.X*v.X;yy=yy+v.Y*v.Y;zz=zz+v.Z*v.Z
    end
    assert(math.abs(sx/1024)<.08 and math.abs(sy/1024)<.08 and math.abs(sz/1024)<.08,"sphere mean sanity")
    assert(xx/1024>.26 and xx/1024<.40 and yy/1024>.26 and yy/1024<.40 and zz/1024>.26 and zz/1024<.40,"sphere second moment sanity")
    assert(sphere:NextNumber()==sphereClone:NextNumber(),"sphere clones advance independently")
    print("ROBLOX_RANDOM_SHUFFLE_VECTOR_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output:logs.Add).Run(lua.Id);
if (!logs.Contains("ROBLOX_RANDOM_SHUFFLE_VECTOR_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("ROBLOX_RANDOM_SHUFFLE_VECTOR_OK");

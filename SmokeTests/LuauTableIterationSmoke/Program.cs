using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(table.foreach)=="function" and type(table.foreachi)=="function" and type(table.getn)=="function" and type(table.maxn)=="function","iteration functions absent")
    local count=0
    local source={[4.5]="x",key="y",[1]=false}
    local result=table.foreach(source,function(k,v) assert(source[k]==v);count=count+1 end)
    assert(count==3 and result==nil,"foreach")
    assert(select("#",table.foreach({},function() error("empty") end))==0,"foreach zero results")
    assert(table.foreach({one=1},function() return false end)==false,"false early return")
    local seen={}
    local seq={4,5,6,n=100}
    assert(table.foreachi(seq,function(i,v) seen[i]=v;if i==2 then return "stop" end end)=="stop","foreachi early")
    assert(seen[1]==4 and seen[2]==5 and seen[3]==nil)
    assert(select("#",table.foreachi({},function() end))==0,"foreachi zero results")
    assert(table.getn({8,9,10,n=90})==3 and table.getn({[-1]=99})==0,"getn")
    assert(table.maxn({[2.25]=1,[99]=2,["1000"]=3})==99 and table.maxn({[-2]=1})==0 and table.maxn({[2.25]=1})==2.25,"maxn")
    assert(not pcall(table.foreach,{},false) and not pcall(table.getn,false) and not pcall(table.maxn,workspace),"bad iterator args")
    assert(table.find({[2147483647]=false,[2147483648]=true},true,2147483647)==nil,"find overflow guard")
    print("LUAU_TABLE_ITERATION_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_TABLE_ITERATION_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_TABLE_ITERATION_OK");

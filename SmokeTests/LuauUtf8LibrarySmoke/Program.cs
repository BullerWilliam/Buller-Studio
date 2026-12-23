using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(utf8)=="table","utf8 library absent")
    assert(type(utf8.char)=="function" and type(utf8.len)=="function" and type(utf8.codepoint)=="function" and type(utf8.codes)=="function" and type(utf8.offset)=="function","utf8 functions absent")
    local s=utf8.char(65,229,128512,32066)
    assert(s=="Aå😀終" and utf8.char()=="" and utf8.char("65")=="A","char")
    assert(utf8.len(s)==4 and utf8.len(s,2,7)==2 and utf8.len(s,-3,-1)==1,"byte lengths")
    assert(utf8.len(s,4,4)==1 and utf8.len(s,11,-1)==0 and utf8.len("")==0,"range")
    local bad,pos=utf8.len(s,3)
    assert(bad==nil and pos==3,"continuation byte")
    local c=table.pack(utf8.codepoint(s,1,-1))
    assert(c.n==4 and c[1]==65 and c[2]==229 and c[3]==128512 and c[4]==32066,"codepoints")
    assert(utf8.codepoint(s,4)==128512 and utf8.codepoint(s,-3)==32066,"single byte start")
    assert(select("#",utf8.codepoint(s,5,4))==0,"empty interval arity")
    assert(not pcall(utf8.codepoint,s,3) and not pcall(utf8.codepoint,s,11),"invalid codepoint indexes")
    assert(utf8.offset(s,1)==1 and utf8.offset(s,2)==2 and utf8.offset(s,3)==4 and utf8.offset(s,4)==8 and utf8.offset(s,5)==11 and utf8.offset(s,6)==nil,"positive offsets")
    assert(utf8.offset(s,-1)==8 and utf8.offset(s,-3)==2 and utf8.offset(s,-4)==1 and utf8.offset(s,-5)==nil,"negative offsets")
    assert(utf8.offset(s,0,3)==2 and utf8.offset(s,0,6)==4 and utf8.offset(s,0,11)==11 and utf8.offset(s,-1,8)==4,"offset continuation")
    assert(utf8.offset("",1)==1 and utf8.offset("",2)==nil,"empty offset")
    assert(not pcall(utf8.offset,s,1,3) and not pcall(utf8.offset,s,1,12) and not pcall(utf8.len,s,0,2),"invalid ranges")
    local seen={}
    for byte,code in utf8.codes(s) do seen[#seen+1]={byte,code} end
    assert(#seen==4 and seen[1][1]==1 and seen[2][1]==2 and seen[3][1]==4 and seen[4][1]==8 and seen[3][2]==128512,"generic iterator")
    local iterator,state,control=utf8.codes(s)
    assert(state==s and control==0)
    local p,v=iterator(state,2)
    assert(p==4 and v==128512 and select("#",iterator(state,8))==0,"iterator tuple")
    local count=0
    for _ in utf8.codes("") do count=count+1 end
    assert(count==0,"empty iterator")
    local nul=utf8.char(0,66,1114111)
    assert(utf8.len(nul)==3 and utf8.codepoint(nul,1)==0 and utf8.codepoint(nul,3)==1114111,"NUL and max scalar")
    local surrogate=string.split("😀","")[1]
    local malformed,where=utf8.len(surrogate)
    assert(malformed==nil and where==1 and not pcall(utf8.codepoint,surrogate),"unpaired UTF16 surrogate")
    assert(not pcall(utf8.char,-1) and not pcall(utf8.char,1114112) and not pcall(utf8.char,55296) and not pcall(utf8.len,{}) and not pcall(utf8.offset,s,"bad"),"invalid args")
    print("LUAU_UTF8_LIBRARY_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_UTF8_LIBRARY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_UTF8_LIBRARY_OK");

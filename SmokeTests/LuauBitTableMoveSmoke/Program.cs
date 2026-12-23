using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(bit32)=="table","bit32 absent")
    assert(type(bit32.countlz)=="function" and type(bit32.countrz)=="function" and type(bit32.byteswap)=="function","bit32 functions absent")
    assert(type(table.pack)=="function" and type(table.move)=="function","table functions absent")
    assert(bit32.countlz(0)==32 and bit32.countrz(0)==32,"zero")
    assert(bit32.countlz(33)==26 and bit32.countrz(40)==3,"counts")
    assert(bit32.countlz(2147483648)==0 and bit32.countrz(2147483648)==31,"MSB")
    assert(bit32.countlz(-1)==0 and bit32.countrz(-1)==0,"signed wrap")
    assert(bit32.byteswap(16909060)==67305985 and bit32.byteswap(-1)==4294967295,"byteswap")
    assert(bit32.byteswap(4294967297)==16777216 and bit32.countlz("64")==25,"wrap/coercion")
    assert(bit32.byteswap("0x10203040")==1076895760,"hex coercion")
    assert(not pcall(bit32.countlz,{}) and not pcall(bit32.countrz) and not pcall(bit32.byteswap,"bad"),"invalid bits")
    local empty=table.pack()
    assert(empty.n==0 and empty[1]==nil,"empty pack")
    local all=table.pack(nil,false,nil,3,nil)
    assert(all.n==5 and all[1]==nil and all[2]==false and all[3]==nil and all[4]==3 and all[5]==nil,"nil pack")
    assert(select("#",table.unpack(all,1,all.n))==5,"unpack arity")
    local sentinel={}
    local a={1,2,3,4}
    assert(table.move(a,1,3,2)==a and a[1]==1 and a[2]==1 and a[3]==2 and a[4]==3,"right overlap")
    assert(table.move(a,2,4,1,a)==a and a[1]==1 and a[2]==2 and a[3]==3 and a[4]==3,"left overlap")
    local calls=0
    local mt={__index=function() calls=calls+1; return 123 end,__newindex=function() calls=calls+1 end}
    local source=setmetatable({[-1]=sentinel,[1]=false},mt)
    local target=setmetatable({[3]="remove",label="preserved"},mt)
    assert(table.move(source,-1,1,2,target)==target,"destination")
    assert(rawget(target,2)==sentinel and rawget(target,3)==nil and rawget(target,4)==false and target.label=="preserved" and calls==0,"raw nil transfer")
    assert(table.move(source,2,1,0,target)==target and calls==0,"empty move")
    assert(table.move(a,1,2,-1)==a and a[-1]==1 and a[0]==2,"nonpositive keys")
    assert(not pcall(table.move,a,1,2,2147483647),"overflow")
    assert(not pcall(table.move,a,1,2,1,workspace) and not pcall(table.move,Vector3.one,1,2,1),"tagged tables")
    assert(not pcall(table.move,a,"bad",2,3) and not pcall(table.move,a,1,2),"invalid indices")
    print("LUAU_BIT_TABLE_MOVE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("LUAU_BIT_TABLE_MOVE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_BIT_TABLE_MOVE_OK");

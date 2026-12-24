using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local v=Vector3.new(2,3,4)
    local st=SharedTable.new({v=v})
    assert(typeof(st.v)=="Vector3" and st.v==v,"typed Vector3 constructor support")
    st.v2=Vector2.new(-1,5)
    st.color=Color3.fromRGB(10,20,30)
    st.frame=CFrame.new(5,6,7)*CFrame.Angles(0,0.5,0)
    st.u=UDim.new(0.5,10)
    st.u2=UDim2.new(0.5,10,0.25,20)
    st.range=NumberRange.new(2,9)
    st.rect=Rect.new(1,2,3,4)
    assert(st.v2==Vector2.new(-1,5) and st.color==Color3.fromRGB(10,20,30))
    assert(typeof(st.frame)=="CFrame" and st.frame.Position==Vector3.new(5,6,7))
    assert(math.abs(st.frame.LookVector.X+math.sin(0.5))<1e-6)
    assert(st.u==UDim.new(0.5,10) and st.u2==UDim2.new(0.5,10,0.25,20))
    assert(st.range.Min==2 and st.range.Max==9 and st.rect.Min==Vector2.new(1,2) and st.rect.Max==Vector2.new(3,4))
    pcall(rawset,v,"X",99)
    assert(st.v.X==2,"source alias isolated")
    local read=st.v
    pcall(rawset,read,"X",42)
    assert(st.v.X==2,"get alias isolated")
    local layout=st.u2
    pcall(rawset,layout.X,"Offset",123)
    assert(st.u2.X.Offset==10,"nested value alias isolated")
    local f=st.frame
    pcall(rawset,f.Position,"X",999)
    assert(st.frame.Position.X==5)
    for k,item in st do
        if k=="v" then pcall(rawset,item,"X",800) end
    end
    assert(st.v.X==2,"iterator alias isolated")
    SharedTable.update(st,"v",function(value)
        pcall(rawset,value,"X",700)
        return Vector3.new(4,5,6)
    end)
    assert(st.v==Vector3.new(4,5,6),"update values")
    assert(not pcall(SharedTable.update,st,"v",function(value) pcall(rawset,value,"X",700); error("failed") end))
    assert(st.v==Vector3.new(4,5,6),"failed update alias isolated")
    local clone=SharedTable.cloneAndFreeze(st,true)
    local c=clone.v
    pcall(rawset,c,"X",666)
    assert(clone.v.X==4 and st.v.X==4)
    assert(not pcall(function() st.bad=DateTime.now() end))
    assert(not pcall(function() st.bad=workspace end))
    assert(not pcall(function() st.bad={X=1,Y=2,Z=3} end))
    print("SHARED_TABLE_VALUE_COPY_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("SHARED_TABLE_VALUE_COPY_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("SHARED_TABLE_VALUE_COPY_OK");

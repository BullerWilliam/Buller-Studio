using BullerStudio.Models;
using BullerStudio.Services;
using System.Buffers.Binary;

var project=new GameProject();
var group=new SceneNode {Type="CanvasGroup",Name="Group"};
var legacy=new SceneNode {Type="UICanvasGroup",Name="Legacy"};
group.Children.Add(new SceneNode {Type="Folder",Name="GroupColor3"});
project.Gui.Children[0].Children.AddRange([group,legacy]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local c,l=g.Group,g.Legacy
assert(c.GroupColor3==Color3.new(1,1,1) and c.GroupTransparency==0,"default tint/alpha shadowed")
assert(c:FindFirstChild("GroupColor3")~=nil,"named child missing")
local colors,alpha=0,0
c:GetPropertyChangedSignal("GroupColor3"):Connect(function(...) assert(select("#",...)==0); colors=colors+1 end)
c:GetPropertyChangedSignal("GroupTransparency"):Connect(function(...) assert(select("#",...)==0); alpha=alpha+1 end)
c.GroupColor3=Color3.fromRGB(20,40,60)
c.GroupColor3=Color3.fromRGB(20,40,60)
assert(c:GetProperty("GroupColor3")==Color3.fromRGB(20,40,60),"direct tint must commit immediately")
assert(not pcall(function() c.GroupColor3="#ff0000" end),"untyped tint assignment accepted")
assert(not pcall(function() c.GroupTransparency=math.huge end),"nonfinite group alpha accepted")
c.GroupTransparency=2
assert(c.GroupTransparency==1 and c:GetProperty("GroupTransparency")==1)
c:SetProperty("GroupTransparency",.5)
assert(c.GroupTransparency==.5)
local clone=c:Clone()
assert(clone.GroupColor3==c.GroupColor3 and clone.GroupTransparency==.5)
c:SetProperty("GroupColor3",Color3.fromRGB(100,120,140))
l.GroupColor3=Color3.fromRGB(11,22,33)
assert(l:GetProperty("GroupColor3")==l.GroupColor3)
task.wait(.05)
assert(colors==2 and alpha==2)
local tween=game:GetService("TweenService"):Create(c,TweenInfo.new(.1,Enum.EasingStyle.Linear),{GroupColor3=Color3.fromRGB(200,100,50),GroupTransparency=0})
tween:Play()
task.wait(.2)
assert(c.GroupColor3==Color3.fromRGB(200,100,50) and c.GroupTransparency==0)
print("LOCAL_CANVAS_GROUP_TINT_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<30;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_CANVAS_GROUP_TINT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_CANVAS_GROUP_TINT_OK");

var shader=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalCanvasGroupTintShader")?.GetMethod("Bytecode")
    ??throw new Exception("Missing tint shader.");
var bytes=(byte[])shader.Invoke(null,null)!;
if(bytes.Length%4!=0)throw new Exception("Invalid shader byte length.");
var code=new uint[bytes.Length/4];
for(int i=0;i<code.Length;i++)code[i]=BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(i*4,4));
if(code[0]!=0xffff0200||code[^1]!=0xffff)throw new Exception("Expected PS 2.0 envelope.");
int Register(uint token)=>(int)(((token>>28)&7)|((token>>8)&24));
var registers=new Dictionary<(int Type,int Index),double[]>();
registers[(2,0)]=[.5,.25,1,1];
var sample=new[]{.3,.2,.1,.4};
int cursor=1,declared=0,operations=0;
while(cursor<code.Length-1)
{
    var instruction=code[cursor++];
    int count=(int)((instruction>>24)&15);
    var opcode=instruction&65535;
    var operands=code.AsSpan(cursor,count).ToArray();
    cursor+=count;
    if(opcode==31)
    {
        if(count!=2||((declared==0&&Register(operands[1])!=3)||(declared==1&&Register(operands[1])!=10)))throw new Exception("Bad sampler/coordinate declaration.");
        declared++;
        continue;
    }
    operations++;
    double[] Source(uint token)
    {
        var value=registers[(Register(token),(int)(token&2047))];
        return Enumerable.Range(0,4).Select(channel=>value[(int)((token>>(16+2*channel))&3)]).ToArray();
    }
    double[] result=opcode switch
    {
        66 when count==3&&Register(operands[1])==3&&Register(operands[2])==10=>sample.ToArray(),
        5 when count==3=>Source(operands[1]).Zip(Source(operands[2]),(a,b)=>a*b).ToArray(),
        1 when count==2=>Source(operands[1]),
        _=>throw new Exception("Unexpected shader instruction.")
    };
    var key=(Register(operands[0]),(int)(operands[0]&2047));
    if(!registers.TryGetValue(key,out var destination))registers[key]=destination=new double[4];
    for(int channel=0;channel<4;channel++)if((operands[0]&(1u<<(16+channel)))!=0)destination[channel]=result[channel];
}
if(cursor!=code.Length-1||declared!=2||operations!=3||!registers[(8,0)].Zip(new[]{.15,.05,.1,.4},(a,b)=>Math.Abs(a-b)<1e-8).All(x=>x))
    throw new Exception("Unexpected shader output/alpha.");
Console.WriteLine("LOCAL_CANVAS_GROUP_SHADER_SEMANTICS_OK");

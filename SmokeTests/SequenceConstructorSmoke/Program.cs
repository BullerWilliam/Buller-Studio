using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local c=Color3.new(.12345,.5,.87654)
local d=Color3.new(.12346,.5,.87654)
local k=ColorSequenceKeypoint.new
local s=ColorSequence.new
assert(k(.25,c).Value==c,'ColorSequenceKeypoint loses Color3 precision')
assert(k(.25,c)~=k(.25,d),'fractional colors collapse')
local a=s(c,d)
assert(a.Keypoints[1].Value==c and a.Keypoints[2].Value==d)
assert(a~=s(c,c) and a==s({k(0,c),k(1,d)}))
local points={k(0,c),k(.5,d),k(1,c)}
local mixed=s(points); points[2]=k(.5,c)
assert(mixed.Keypoints[2].Value==d and mixed==s({k(0,c),k(.5,d),k(1,c)}))
assert(k(-.01,c)==nil and k(1.01,c)==nil and k(0,{R=0,G=0,B=0})==nil)
assert(s({k(.1,c),k(1,d)})==nil and s({k(0,c),k(.8,d)})==nil)
assert(s({k(0,c),k(.8,c),k(.2,d),k(1,c)})==nil)
assert(s({[1]=k(0,c),[3]=k(1,d)})==nil)
assert(s({k(0,c)})==nil and s({})==nil)
local n=NumberSequence.new; local p=NumberSequenceKeypoint.new
local np={p(0,0),p(.5,2,.25),p(.5,4,.5),p(1,1)}
local seq=n(np); np[2]=p(.5,99)
assert(#seq.Keypoints==4 and seq.Keypoints[2].Value==2 and seq.Keypoints[3].Value==4)
assert(seq.Keypoints[2].Envelope==.25 and seq.Keypoints[3].Envelope==.5)
assert(seq~=n({p(0,0),p(.5,4,.5),p(1,1)}))
assert(n(1,2)==n({p(0,1),p(1,2)}))
assert(p(-.01,1)==nil and p(1.01,1)==nil and p(0,1,-1)==nil)
assert(n({p(0,1),p(.8,2)})==nil and n({p(.1,1),p(1,2)})==nil)
assert(n({p(0,1),p(.7,1),p(.3,1),p(1,2)})==nil)
assert(n({[1]=p(0,1),[3]=p(1,1)})==nil and n({p(0,1)})==nil)
local many={}; for i=0,20 do many[i+1]=p(i/20,i) end; assert(n(many)==nil)
local manyColor={}; for i=0,20 do manyColor[i+1]=k(i/20,c) end; assert(s(manyColor)==nil)
print('SEQUENCE_CONSTRUCTOR_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["SEQUENCE_CONSTRUCTOR_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("SEQUENCE_CONSTRUCTOR_OK");

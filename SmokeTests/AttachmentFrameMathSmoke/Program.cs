using BullerStudio.Models;
using BullerStudio.Services;
var p=new SceneNode{Type="Part",Position=[10,20,30],Rotation=[0,90,0]};
var a=new SceneNode{Type="Attachment",Position=[2,3,4],Rotation=[20,15,-25]};
var b=new SceneNode{Type="Bone",Position=[1,2,3],Rotation=[-10,15,20]};
var folder=new SceneNode{Type="Folder"};
var parents=new Dictionary<SceneNode,SceneNode>{{a,p},{b,a},{folder,p}};
SceneNode? Parent(SceneNode n)=>parents.GetValueOrDefault(n);
bool Read(SceneNode n,out float[] frame)=>InstancePivotMath.TryFrame(n.Position,n.Rotation,out frame);
if(!AttachmentFrameMath.TryWorld(a,Parent,Read,Read,out var world))throw new Exception("compose");
Near(world[0],14);Near(world[1],23);Near(world[2],28);
if(!AttachmentFrameMath.TryWorld(b,Parent,Read,Read,out var nested)||!Read(b,out var bLocal)||!CFrameDirection.TryCompose(world,bLocal,false,out var expected))throw new Exception("nested");
Compare(nested,expected);
if(!AttachmentFrameMath.TryLocal(a,world,true,Parent,Read,Read,out var localPosition,out var localRotation)||!InstancePivotMath.TryFrame(localPosition,localRotation,out var local)||!Read(a,out var aLocal))throw new Exception("world inverse");
Compare(local,aLocal);
parents[a]=folder;
if(!AttachmentFrameMath.TryWorld(a,Parent,Read,Read,out var viaFolder))throw new Exception("ancestor");
Compare(world,viaFolder);
parents.Remove(a);
if(!AttachmentFrameMath.TryWorld(a,Parent,Read,Read,out var detached))throw new Exception("detached");
Compare(detached,aLocal);
parents[a]=b;
if(AttachmentFrameMath.TryWorld(a,Parent,Read,Read,out _))throw new Exception("cycle");
if(AttachmentFrameMath.TryLocal(a,[1,2,3],false,Parent,Read,Read,out _,out _))throw new Exception("invalid");
Console.WriteLine("ATTACHMENT_FRAME_MATH_OK");
static void Near(float a,float b){if(Math.Abs(a-b)>.001f)throw new Exception($"component {a} not {b}");}
static void Compare(float[] a,float[] b){for(var i=0;i<12;i++)Near(a[i],b[i]);}

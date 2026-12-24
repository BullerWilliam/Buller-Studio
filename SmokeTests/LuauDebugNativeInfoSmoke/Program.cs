using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Name="DebugNativeInfo", Source="""
local n,v=debug.info(print,'a'); assert(n==0 and v==true,'native arity')
local f,n2,vararg,s,l=debug.info(print,'fasl'); assert(f==print and n2==0 and vararg==true and s=='[C]' and l==-1,'native mixed metadata')
local wf,wn,wv,ws,wl,wname=debug.info(warn,'fasln'); assert(wf==warn and wn==0 and wv==true and ws=='[C]' and wl==-1 and wname=='warn','registered warn metadata')
local original=print; local alias=original; local pn,pv=debug.info(alias,'a'); assert(pn==0 and pv==true,'alias identity')
print=function(...) return ... end
assert(not pcall(debug.info,print,'a'),'replacement closure not builtin')
local name=debug.info(original,'n'); assert(name=='print','captured builtin identity')
print=original
local nf,p,a,src,ln,name=debug.info(0,'fasln'); assert(nf==debug.info and p==0 and a==true and src=='[C]' and ln==-1 and name=='info','current native frame')
local current=coroutine.running(); if current then local fn,count,variadic=debug.info(current,0,'fa'); assert(fn==debug.info and count==0 and variadic==true,'explicit current thread') end
assert(select('#',debug.info(100000,'fa'))==0,'missing frame')
assert(select('#',debug.info(100000,'xx'))==0,'missing frame before option validation')
local co=coroutine.create(function() coroutine.yield() end)
assert(select('#',debug.info(co,0,'fa'))==0,'pending frame')
assert(coroutine.resume(co)); assert(select('#',debug.info(co,100000,'fa'))==0,'missing suspended frame')
assert(coroutine.resume(co)); assert(select('#',debug.info(co,0,'fa'))==0,'dead frame')
local function luaFn(a,b,...) return a end
assert(not pcall(debug.info,luaFn,'a') and not pcall(debug.info,1,'f'),'unsupported remains explicit')
assert(not pcall(debug.info,0,'aa') and not pcall(debug.info,0,'z'),'invalid native options')
print('LUAU_DEBUG_NATIVE_INFO_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_DEBUG_NATIVE_INFO_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_DEBUG_NATIVE_INFO_OK");

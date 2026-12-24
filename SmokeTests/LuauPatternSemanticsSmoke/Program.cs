using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
local b=string.char(128,233,255)
assert(string.match(b,'%a')==nil,'ascii alphabetic')
assert(string.match(b,'%A')==string.char(128),'ascii complement')
assert(string.match('A'..b..'Z','%a+')=='A','alpha range')
assert(string.match('A1_-','%w+')=='A1','alphanumeric')
assert(string.match('A_F','[%a_]+')=='A_F','bracket class')
assert(string.match(b,'[^%a]+')==b,'negated bracket')
assert(string.match('1A','%f[%a]%a')=='A','frontier')
local f,t=string.find('x'..b..'x',b,1,true); assert(f==2 and t==4,'plain binary')
local nul=string.char(0); f,t=string.find('a'..nul..'b',nul,1,true); assert(f==2 and t==2,'plain nul')
assert(string.match('a'..nul..'b','%z')==nul,'nul class')
assert(string.gsub('A'..b..'Z','%a','x')=='x'..b..'x','ASCII gsub')
local captures={}; for x in string.gmatch('A'..b..'Z','%a') do captures[#captures+1]=x end
assert(#captures==2 and captures[1]=='A' and captures[2]=='Z','ASCII gmatch')
local unchanged, count=string.gsub('aaa','a','b',-1); assert(unchanged=='aaa' and count==0,'negative substitution limit')
assert(string.match('A'..b,'[%A]+')==b,'complement inside bracket')
assert(string.match('a09z','%x+')=='a09','hex')
assert(string.match('!'..b,'%p')=='!' and string.match(']-^%','%p+')==']-^%','punctuation')
assert(string.match('a'..string.char(1,127),'%c+')==string.char(1,127),'control')
assert(string.match('a'..string.char(9,10,13,32),'%s+')==string.char(9,10,13,32),'space')
assert(string.match(b..'!','%g')=='!','graphic')
assert(string.match('zAZ','%u+')=='AZ' and string.match('Zab','%l+')=='ab','case classes')
assert(string.match('%a','%%a')=='%a' and string.match('x%y','%bxy')=='x%y','escaped/balanced delimiters')
assert(string.find('a','',2,true)==2 and string.find('a','',3,true)==nil,'plain empty boundary')
assert(string.match('()','%b()')=='()','balanced')
assert(string.match('a12b','a(%d+)b')=='12','capture')
local classes={a=function(n)return n>=65 and n<=90 or n>=97 and n<=122 end,c=function(n)return n<32 or n==127 end,d=function(n)return n>=48 and n<=57 end,g=function(n)return n>=33 and n<=126 end,l=function(n)return n>=97 and n<=122 end,p=function(n)return n>=33 and n<=47 or n>=58 and n<=64 or n>=91 and n<=96 or n>=123 and n<=126 end,s=function(n)return n>=9 and n<=13 or n==32 end,u=function(n)return n>=65 and n<=90 end,w=function(n)return n>=65 and n<=90 or n>=97 and n<=122 or n>=48 and n<=57 end,x=function(n)return n>=65 and n<=70 or n>=97 and n<=102 or n>=48 and n<=57 end,z=function(n)return n==0 end}
for name, expected in pairs(classes) do
    for n=0,255 do
        local input=string.char(n); local yes=expected(n)
        assert((string.match(input,'^%'..name..'$')~=nil)==yes,name..':'..n)
        assert((string.match(input,'^%'..name:upper()..'$')~=nil)~=yes,'complement '..name..':'..n)
        assert((string.match(input,'^[%'..name..']$')~=nil)==yes,'bracket '..name..':'..n)
        assert((string.match(input,'^[%'..name:upper()..']$')~=nil)~=yes,'bracket complement '..name..':'..n)
    end
end
print('LUAU_PATTERN_SEMANTICS_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_PATTERN_SEMANTICS_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_PATTERN_SEMANTICS_OK");

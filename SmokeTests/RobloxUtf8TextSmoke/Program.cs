using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(utf8.graphemes)=="function" and type(utf8.nfcnormalize)=="function" and type(utf8.nfdnormalize)=="function","Roblox utf8 text functions absent")
    local decomposed="e"..utf8.char(0x301)
    local composed=utf8.char(0xE9)
    assert(utf8.nfcnormalize(decomposed)==composed and utf8.nfdnormalize(composed)==decomposed)
    assert(utf8.len(decomposed)==2 and utf8.len(utf8.nfcnormalize(decomposed))==1)
    local hangul=utf8.char(0xAC00)
    assert(utf8.nfdnormalize(hangul)==utf8.char(0x1100,0x1161) and utf8.nfcnormalize(utf8.char(0x1100,0x1161))==hangul)
    assert(utf8.nfcnormalize("")=="" and utf8.nfdnormalize("plain")=="plain")
    local function clusters(text, expected, first, last)
        local k=0
        for a,b in utf8.graphemes(text,first,last) do
            k=k+1
            assert(expected[k] and a==expected[k][1] and b==expected[k][2],"cluster "..k.." byte range")
        end
        assert(k==#expected,"cluster count")
    end
    local text="a"..decomposed.."b"
    clusters(text,{{1,1},{2,4},{5,5}})
    clusters(text,{{2,4}},2,4)
    clusters(text,{{2,4}},-4,-2)
    clusters("",{})
    clusters("abc",{},4,3)
    local flag=utf8.char(0x1F1E9,0x1F1F0)
    local family=utf8.char(0x1F469,0x200D,0x1F467)
    clusters(flag.."x"..family,{{1,8},{9,9},{10,20}})
    clusters("\r\n".."x",{{1,2},{3,3}})
    local it=utf8.graphemes("ab")
    local a,b=it(); assert(a==1 and b==1)
    a,b=it(); assert(a==2 and b==2)
    assert(it()==nil)
    local bad=string.char(0xD800)
    assert(not pcall(utf8.nfcnormalize,bad) and not pcall(utf8.nfdnormalize,bad))
    assert(not pcall(utf8.graphemes,bad) and not pcall(utf8.graphemes,text,4,5))
    assert(not pcall(utf8.graphemes,text,1,3) and not pcall(utf8.graphemes,text,0,5))
    assert(not pcall(utf8.nfcnormalize,{}) and not pcall(utf8.graphemes,true))
    print("ROBLOX_UTF8_TEXT_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("ROBLOX_UTF8_TEXT_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("ROBLOX_UTF8_TEXT_OK");

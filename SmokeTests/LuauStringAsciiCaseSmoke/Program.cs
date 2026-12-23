using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(string.lower("ABCÅÉİ😀XYZ")=="abcÅÉİ😀xyz","lower only ASCII")
    assert(string.upper("abcåéı😀xyz")=="ABCåéı😀XYZ","upper only ASCII")
    assert(("HELLOÅ"):lower()=="helloÅ" and ("helloø"):upper()=="HELLOø")
    for byte=0,255 do
        local c=string.char(byte)
        local lower=byte>=65 and byte<=90 and byte+32 or byte
        local upper=byte>=97 and byte<=122 and byte-32 or byte
        assert(string.byte(string.lower(c))==lower,"lower byte "..byte)
        assert(string.byte(string.upper(c))==upper,"upper byte "..byte)
    end
    assert(string.lower("")=="" and string.upper("")=="")
    assert(string.lower(123)=="123" and string.upper(123)=="123")
    assert(not pcall(string.lower,{}) and not pcall(string.upper,true))
    print("LUAU_STRING_ASCII_CASE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LUAU_STRING_ASCII_CASE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_STRING_ASCII_CASE_OK");

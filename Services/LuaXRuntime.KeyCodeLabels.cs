using System.Runtime.InteropServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public static class LocalLogicalKeyLabels
{
    private static readonly string[] NumberKeys = ["Zero","One","Two","Three","Four","Five","Six","Seven","Eight","Nine"];

    public static string Display(string key, bool abbreviated = false, Func<uint,uint>? mapCharacter = null)
    {
        if (abbreviated)
        {
            var compact = key switch
            {
                "Backspace" => "Bksp", "Escape" => "Esc",
                "LeftControl" => "LCtrl", "RightControl" => "RCtrl",
                "LeftShift" => "LShift", "RightShift" => "RShift",
                "LeftAlt" => "LAlt", "RightAlt" => "RAlt",
                "PageUp" => "PgUp", "PageDown" => "PgDn",
                "Insert" => "Ins", "Delete" => "Del", _ => null
            };
            if (compact is not null) return compact;
        }

        var digit = Array.IndexOf(NumberKeys,key);
        var (virtualKey,fallback) = digit >= 0
            ? ((uint)(0x30+digit),digit.ToString(System.Globalization.CultureInfo.InvariantCulture))
            : key switch
            {
                "Minus" => (0xBDu,"-"), "Equals" => (0xBBu,"="),
                "LeftBracket" => (0xDBu,"["), "RightBracket" => (0xDDu,"]"),
                "BackSlash" => (0xDCu,"\\"),
                "Semicolon" => (0xBAu,";"), "Quote" => (0xDEu,"'"),
                "Comma" => (0xBCu,","), "Period" => (0xBEu,"."),
                "Slash" => (0xBFu,"/"), "Backquote" => (0xC0u,"`"),
                "Multiply" => (0x6Au,"*"), "Add" => (0x6Bu,"+"), "Subtract" => (0x6Du,"-"),
                "Decimal" => (0x6Eu,"."), "Divide" => (0x6Fu,"/"),
                _ => (0u,key)
            };
        if (virtualKey==0) return fallback;
        var mapped=(mapCharacter??CurrentWindowsCharacter)(virtualKey);
        var character=(char)(mapped&0xffff);
        return character!='\0' && !char.IsControl(character) && !char.IsSurrogate(character) && !char.IsWhiteSpace(character)
            ? character.ToString():fallback;
    }

    private static uint CurrentWindowsCharacter(uint virtualKey)
    {
        if(!OperatingSystem.IsWindows()) return 0;
        try
        {
            var layout=GetKeyboardLayout(0);
            return layout==IntPtr.Zero ? 0 : MapVirtualKeyExW(virtualKey,2,layout);
        }
        catch(DllNotFoundException) { return 0; }
        catch(EntryPointNotFoundException) { return 0; }
    }

    [DllImport("user32.dll",ExactSpelling=true)]
    private static extern IntPtr GetKeyboardLayout(uint threadId);
    [DllImport("user32.dll",ExactSpelling=true)]
    private static extern uint MapVirtualKeyExW(uint code,uint mapType,IntPtr layout);
}

public sealed partial class LuaXRuntime
{
    private void InstallLocalKeyCodeLabelEnum(Table enums)
    {
        var items=new Table(script);
        foreach(var name in new[]{"Default","Abbreviated"}) items.Set(name,DynValue.NewString(name));
        items.ReadOnly=true;
        enums.Set("KeyCodeStringFormat",DynValue.NewTable(items));
    }

    private void InstallLocalKeyCodeLabelMethod(Table service)
    {
        service.Set("GetStringForKeyCode",DynValue.NewCallback((_,args)=>
        {
            if(currentGameScript is not { } owner || !IsClientScriptContext(FindScriptNode(owner.Id)) || !IsTaskOwnerActive(owner))
                throw new ScriptRuntimeException("Key code labels require a client script.");
            var index=GetServiceMethodArgumentIndex(service,args);
            if(args.Count<index+1 || args.Count>index+2 || args[index].Type!=DataType.String
                || !SupportedKeyCodes.Contains(args[index].String,StringComparer.Ordinal))
                throw new ScriptRuntimeException("GetStringForKeyCode expects a key code and optional label format.");
            var abbreviated=false;
            if(args.Count==index+2 && !args[index+1].IsNil())
            {
                if(args[index+1].Type!=DataType.String || args[index+1].String is not ("Default" or "Abbreviated"))
                    throw new ScriptRuntimeException("Invalid key code label format.");
                abbreviated=args[index+1].String=="Abbreviated";
            }
            return DynValue.NewString(LocalLogicalKeyLabels.Display(args[index].String,abbreviated));
        }));
    }
}

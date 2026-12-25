using System.Text;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauPatternClasses()
    {
        if (script.Globals.Get("string").Type != DataType.Table) return;
        var library = script.Globals.Get("string").Table;
        var transform = DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 0 || args[0].Type is not (DataType.String or DataType.Number) || args[0].CastToString() is not { } pattern)
                throw new ScriptRuntimeException("string pattern must be a string.");
            return DynValue.NewString(ExpandAsciiPatternClasses(pattern));
        });
        var factory = script.DoString("""
            local type, tonumber, tostring, error = type, tonumber, tostring, error
            local pack, unpack = table.pack, table.unpack
            local sub, len, concat, trunc = string.sub, string.len, table.concat, math.modf
            return function(native, transform, find, plainFind, substitute, replacementText, isLiteral, match, iterate, literalCallback, captureFreeCallback, balancedSubstitute)
                if find then
                    return function(s, p, init, plain)
                        if plain or isLiteral(p) then return plainFind(s, p, init) end
                        return native(s, transform(p), init, plain)
                    end
                end
                if match then
                    return function(s, p, init)
                        if p=='' then
                            if plainFind(s,p,init)==nil then return nil end
                            return ''
                        end
                        return native(s,transform(p),init)
                    end
                end
                if iterate then
                    return function(s, p)
                        if p=='()' then
                            local st=type(s)
                            if st~='string' and st~='number' then error('string.gmatch expects a string') end
                            local finish, position=len(tostring(s))+1, 0
                            return function()
                                position=position+1
                                if position<=finish then return position end
                            end
                        end
                        local iterator = native(s, transform(p))
                        local done=false
                        return function()
                            if done then return end
                            local results=pack(iterator())
                            if results[1]==nil then done=true; return end
                            return unpack(results,1,results.n)
                        end
                    end
                end
                if substitute then
                    return function(s, p, replacement, limit)
                        if literalCallback(p,replacement) then
                            local st,rt=type(s),type(replacement)
                            if st~='string' and st~='number' then error('string.gsub expects a string') end
                            s,p=tostring(s),tostring(p)
                            local length=len(s)
                            if length>16777216 then error('string.gsub source exceeds local limit') end
                            if limit==nil then limit=length+1 else
                                limit=tonumber(limit)
                                if limit==nil then error('string.gsub expects a numeric limit') end
                                limit=trunc(limit)
                                if limit~=limit or limit< -2147483648 or limit>2147483647 then error('string.gsub limit outside local range') end
                            end
                            if limit<=0 then return s,0 end
                            local parts,total,cursor,count={},0,1,0
                            local function append(text)
                                if text=='' then return end
                                total=total+len(text)
                                if total>16777216 or #parts>=1000000 then error('string.gsub result exceeds local limit') end
                                parts[#parts+1]=text
                            end
                            while count<limit do
                                local first,last=plainFind(s,p,cursor)
                                if first==nil then break end
                                if count>=1000000 then error('string.gsub substitution count exceeds local limit') end
                                append(sub(s,cursor,first-1))
                                local value
                                if rt=='function' then value=replacement(p)
                                else value=replacement[p] end
                                if value==nil or value==false then value=p end
                                local vt=type(value)
                                if vt~='string' and vt~='number' then error('invalid replacement value') end
                                append(tostring(value))
                                cursor=last+1
                                count=count+1
                            end
                            append(sub(s,cursor))
                            return concat(parts),count
                        end
                        if limit ~= nil and tonumber(limit) and tonumber(limit) <= 0 then
                            local st, rt = type(s), type(replacement)
                            if st ~= 'string' and st ~= 'number' then error('string.gsub expects a string') end
                            if rt ~= 'string' and rt ~= 'number' and rt ~= 'function' and rt ~= 'table' then error('string.gsub invalid replacement') end
                            transform(p)
                            return tostring(s), 0
                        end
                        local balancedReplacement = replacement
                        if type(replacement) == 'table' then balancedReplacement = function(key) return replacement[key] end end
                        local balanced, balancedCount = balancedSubstitute(s, p, balancedReplacement, limit)
                        if balanced ~= nil then return balanced, balancedCount end
                        local pattern=transform(p)
                        if captureFreeCallback(p,replacement) then
                            local rt=type(replacement)
                            local function wholeReplacement(whole)
                                local value
                                if rt=='function' then value=replacement(whole)
                                else value=replacement[whole] end
                                if value==nil or value==false then return whole end
                                local vt=type(value)
                                if vt~='string' and vt~='number' then error('invalid replacement value') end
                                return tostring(value)
                            end
                            return native(s,'('..pattern..')',wholeReplacement,limit)
                        end
                        if type(replacement)=='string' then
                            local normalized,invalid=replacementText(pattern,replacement)
                            if invalid then
                                local _,matches=native(s,pattern,'',limit)
                                if matches>0 then error(invalid) end
                                return tostring(s),0
                            end
                            replacement=normalized
                        end
                        return native(s, pattern, replacement, limit)
                    end
                end
                return function(s, p, ...)
                    return native(s, transform(p), ...)
                end
            end
            """);
        var isLiteral = DynValue.NewCallback((_, args) => DynValue.NewBoolean(
            args.Count > 0 && args[0].Type is DataType.String or DataType.Number &&
            args[0].CastToString() is { } pattern && pattern.IndexOfAny("^$*+?.([%-".ToCharArray()) < 0));
        var literalCallback = DynValue.NewCallback((_, args) => DynValue.NewBoolean(
            args.Count >= 2 && args[0].Type is DataType.String or DataType.Number &&
            args[0].CastToString() is { Length: > 0 } pattern && pattern.IndexOfAny("^$*+?.([%-)".ToCharArray()) < 0 &&
            (args[1].Type is DataType.Function or DataType.ClrFunction ||
             args[1].Type == DataType.Table && !runtimeTypeTags.TryGetValue(args[1].Table, out var ignored))));
        var captureFreeCallback = DynValue.NewCallback((_, args) => DynValue.NewBoolean(
            args.Count >= 2 && args[0].Type is DataType.String or DataType.Number &&
            args[0].CastToString() is { Length: > 0 } pattern && CanCaptureWholeNonemptyPattern(pattern) &&
            (args[1].Type is DataType.Function or DataType.ClrFunction ||
             args[1].Type == DataType.Table && !runtimeTypeTags.TryGetValue(args[1].Table, out var ignored))));
        var replacementText = DynValue.NewCallback((_, args) => NormalizeGsubReplacement(args[0].String, args[1].String));
        foreach (var member in new[] { "find", "match", "gmatch", "gsub" })
        {
            var native = library.Get(member);
            if (native.Type is DataType.Function or DataType.ClrFunction)
                library.Set(member, script.Call(factory, native, transform, DynValue.NewBoolean(member == "find"), DynValue.NewCallback((_, args) => FindPlainLuauString(args)), DynValue.NewBoolean(member == "gsub"), replacementText, isLiteral, DynValue.NewBoolean(member == "match"), DynValue.NewBoolean(member == "gmatch"), literalCallback, captureFreeCallback,
                    DynValue.NewCallback((_, args) => BalancedGsub(args))));
        }
    }

    private DynValue BalancedGsub(CallbackArguments args)
    {
        if (args.Count < 2 || args[0].Type is not (DataType.String or DataType.Number) || args[1].Type is not (DataType.String or DataType.Number)) return DynValue.Nil;
        var source = args[0].CastToString() ?? string.Empty;
        var pattern = args[1].CastToString() ?? string.Empty;
        if (pattern.Length != 4 || pattern[0] != '%' || pattern[1] != 'b') return DynValue.Nil;
        char open = pattern[2], close = pattern[3];
        if (open > 127 || close > 127) return DynValue.Nil;
        if (source.Length > 16777216) throw new ScriptRuntimeException("string.gsub source exceeds local limit");
        var requested = args.Count < 4 || args[3].IsNil() ? source.Length + 1d : args[3].CastToNumber() ?? double.NaN;
        if(!double.IsFinite(requested)||Math.Truncate(requested)<int.MinValue||Math.Truncate(requested)>int.MaxValue)
            throw new ScriptRuntimeException("string.gsub numeric limit outside local range");
        int limit=(int)Math.Truncate(requested);
        if (limit <= 0) return DynValue.NewTuple(DynValue.NewString(source), DynValue.NewNumber(0));
        var replacement = args[2];
        if (replacement.Type is not (DataType.String or DataType.Number or DataType.Function or DataType.ClrFunction or DataType.Table))
            throw new ScriptRuntimeException("string.gsub invalid replacement");
        var pairs = new Dictionary<int,int>();
        var starts = new Stack<int>();
        for (int i=0;i<source.Length;i++)
        {
            if (source[i]==close && starts.Count>0) pairs.Add(starts.Pop(),i+1);
            else if (source[i]==open) starts.Push(i);
        }
        var output = new System.Text.StringBuilder(); int cursor = 0, search = 0, count = 0;
        while (count < limit && search < source.Length)
        {
            int start = source.IndexOf(open, search); if (start < 0) break;
            if (!pairs.TryGetValue(start,out int end)) { search = start + 1; continue; }
            if(count>=1000000)throw new ScriptRuntimeException("string.gsub substitution count exceeds local limit");
            var whole = source[start..end];
            if((long)output.Length+start-cursor>16777216)throw new ScriptRuntimeException("string.gsub result exceeds local limit");
            output.Append(source[cursor..start]);
            DynValue value = replacement.Type is DataType.Function or DataType.ClrFunction
                ? script.Call(replacement, DynValue.NewString(whole))
                : replacement.Type == DataType.Table ? replacement.Table.Get(whole) : DynValue.NewString(replacement.CastToString() ?? string.Empty);
            if (value.Type==DataType.Tuple) value=value.Tuple.Length>0?value.Tuple[0]:DynValue.Nil;
            if (value.IsNil() || value.Type == DataType.Boolean && !value.Boolean) value = DynValue.NewString(whole);
            if (value.Type is not (DataType.String or DataType.Number)) throw new ScriptRuntimeException("invalid replacement value");
            var text = value.CastToString() ?? string.Empty;
            if (replacement.Type is DataType.String or DataType.Number)
                text = ExpandBalancedReplacement(text, whole);
            if((long)output.Length+text.Length>16777216)throw new ScriptRuntimeException("string.gsub result exceeds local limit");
            output.Append(text); cursor = end; search = end; count++;
        }
        if((long)output.Length+source.Length-cursor>16777216)throw new ScriptRuntimeException("string.gsub result exceeds local limit");
        output.Append(source[cursor..]); return DynValue.NewTuple(DynValue.NewString(output.ToString()), DynValue.NewNumber(count));
    }

    private static string ExpandBalancedReplacement(string replacement, string whole)
    {
        var result = new System.Text.StringBuilder(replacement.Length);
        for (var i = 0; i < replacement.Length; i++)
        {
            if (replacement[i] != '%') { result.Append(replacement[i]); continue; }
            if (++i >= replacement.Length) throw new ScriptRuntimeException("invalid use of '%' in replacement string");
            if (replacement[i] == '%') result.Append('%');
            else if (replacement[i] is '0' or '1') result.Append(whole);
            else throw new ScriptRuntimeException("invalid capture index in replacement string");
        }
        return result.ToString();
    }

    private static bool CanCaptureWholeNonemptyPattern(string pattern)
    {
        if (pattern.IndexOfAny("()^$*?\0".ToCharArray()) >= 0) return false;
        bool canRepeat = false, hasAtom = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            char token = pattern[i];
            if (token == '%')
            {
                if (++i >= pattern.Length || pattern[i] is 'b' or 'f' or >= '0' and <= '9') return false;
            }
            else if (token == '[')
            {
                bool closed = false;
                for (int j = ++i; i < pattern.Length; i++)
                {
                    if (pattern[i] == '%' && i + 1 < pattern.Length) { i++; continue; }
                    if (pattern[i] == ']' && i > j) { closed = true; break; }
                }
                if (!closed) return false;
            }
            else if (token == '+')
            {
                if (!canRepeat) return false;
                canRepeat = false;
                continue;
            }
            else if (token == '-') return false;
            canRepeat = true;
            hasAtom = true;
        }
        return hasAtom;
    }

    private static DynValue NormalizeGsubReplacement(string pattern, string replacement)
    {
        if (!replacement.Contains('%')) return DynValue.NewString(replacement);
        int captures = 0;
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            if (c == '%' && i + 1 < pattern.Length)
            {
                char escaped = pattern[++i];
                if (escaped == 'b') i = Math.Min(i + 2, pattern.Length - 1);
                continue;
            }
            if (c == '[')
            {
                if (i + 1 < pattern.Length && pattern[i + 1] == '^') i++;
                do
                {
                    i++;
                    if (i < pattern.Length && pattern[i] == '%' && i + 1 < pattern.Length) i++;
                } while (i + 1 < pattern.Length && pattern[i + 1] != ']');
                if (i + 1 < pattern.Length && pattern[i + 1] == ']') i++;
                continue;
            }
            if (c == '(') captures++;
        }
        var text = new StringBuilder(replacement.Length);
        for (int i = 0; i < replacement.Length; i++)
        {
            char c = replacement[i];
            text.Append(c);
            if (c != '%') continue;
            if (++i == replacement.Length || replacement[i] is not ('%' or >= '0' and <= '9'))
                return DynValue.NewTuple(DynValue.NewString(replacement), DynValue.NewString("invalid use of '%' in replacement string"));
            char code = replacement[i];
            if (code is >= '1' and <= '9' && code - '0' > Math.Max(captures, 1))
                return DynValue.NewTuple(DynValue.NewString(replacement), DynValue.NewString("invalid capture index in replacement string"));
            text.Append(captures == 0 && code == '1' ? '0' : code);
        }
        return DynValue.NewString(text.ToString());
    }

    private static DynValue FindPlainLuauString(CallbackArguments args)
    {
        static string Read(CallbackArguments args, int index) => args.Count > index && args[index].Type is DataType.String or DataType.Number
            && args[index].CastToString() is { } text ? text : throw new ScriptRuntimeException("string.find expects strings.");
        var source = Read(args, 0);
        var pattern = Read(args, 1);
        double start = args.Count < 3 || args[2].IsNil() ? 1 : Math.Truncate(args[2].CastToNumber() ?? double.NaN);
        if (!double.IsFinite(start) || start < int.MinValue || start > int.MaxValue)
            throw new ScriptRuntimeException("string.find expects a signed 32-bit starting index.");
        if (start < 0) start += (long)source.Length + 1;
        start = Math.Max(1, start);
        if (start > (long)source.Length + 1) return DynValue.Nil;
        int found = source.IndexOf(pattern, (int)start - 1, StringComparison.Ordinal);
        return found < 0 ? DynValue.Nil : DynValue.NewTuple(DynValue.NewNumber(found + 1), DynValue.NewNumber(found + pattern.Length));
    }

    private static bool IsAsciiPatternClass(char code) => "acdglpsuwxz".Contains(char.ToLowerInvariant(code)) && code <= 127;

    private static bool InAsciiPatternClass(char code, char value) => char.ToLowerInvariant(code) switch
    {
        'a' => value is >= 'A' and <= 'Z' or >= 'a' and <= 'z',
        'c' => value < 32 || value == 127,
        'd' => value is >= '0' and <= '9',
        'g' => value is >= '!' and <= '~',
        'l' => value is >= 'a' and <= 'z',
        'p' => value is >= '!' and <= '/' or >= ':' and <= '@' or >= '[' and <= '`' or >= '{' and <= '~',
        's' => value == ' ' || value is >= '\t' and <= '\r',
        'u' => value is >= 'A' and <= 'Z',
        'w' => value is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9',
        'x' => value is >= 'A' and <= 'F' or >= 'a' and <= 'f' or >= '0' and <= '9',
        'z' => value == 0,
        _ => false
    };

    private static void AppendPatternClassLiteral(StringBuilder result, char c)
    {
        if (c == 0) { result.Append("%z"); return; }
        if (c is '%' or ']' or '-' or '^' or '[') result.Append('%');
        result.Append(c);
    }

    private static bool TryExpandComplementBracket(string pattern, int start, out string expanded, out int end)
    {
        expanded = "";
        end = start;
        int index = start + 1;
        bool negated = index < pattern.Length && pattern[index] == '^';
        if (negated) index++;
        var accepted = new bool[128];
        bool complement = false, first = true;
        while (index < pattern.Length)
        {
            if (pattern[index] == ']' && !first)
            {
                if (!complement || accepted.All(value => value)) return false;
                var result = new StringBuilder(130);
                result.Append(negated ? "[" : "[^");
                for (int i = 0; i < accepted.Length; i++) if (!accepted[i]) AppendPatternClassLiteral(result, (char)i);
                result.Append(']');
                expanded = result.ToString(); end = index; return true;
            }
            first = false;
            char token = pattern[index++];
            if (token == '%')
            {
                if (index >= pattern.Length) return false;
                token = pattern[index++];
                if (IsAsciiPatternClass(token))
                {
                    bool invert = token is >= 'A' and <= 'Z';
                    complement |= invert;
                    for (int i = 0; i < accepted.Length; i++) accepted[i] |= InAsciiPatternClass(token, (char)i) != invert;
                    continue;
                }
            }
            if (index + 1 < pattern.Length && pattern[index] == '-' && pattern[index + 1] != ']')
            {
                char last = pattern[index + 1];
                if (last == '%') return false;
                for (int i = token; i <= last && i < accepted.Length; i++) accepted[i] = true;
                index += 2;
            }
            else if (token < accepted.Length) accepted[token] = true;
        }
        return false;
    }

    private static string ExpandAsciiPatternClasses(string pattern)
    {
        if (!pattern.Contains('%')) return pattern;
        if (pattern.Length > 1048576) throw new ScriptRuntimeException("string pattern exceeds local limit.");
        var result = new StringBuilder(pattern.Length);
        bool bracket = false, firstBracket = false;
        void AppendClass(char code)
        {
            bool complement = code is >= 'A' and <= 'Z';
            if (!bracket) result.Append(complement ? "[^" : "[");
            var contents = char.ToLowerInvariant(code) switch
            {
                'a' => "A-Za-z", 'c' => "%z\u0001-\u001f\u007f", 'd' => "0-9", 'g' => "!-~", 'l' => "a-z",
                'p' => "!-/:-@[-`{-~", 's' => "\t-\r ", 'u' => "A-Z", 'w' => "A-Za-z0-9", 'x' => "A-Fa-f0-9", 'z' => "%z", _ => ""
            };
            result.Append(contents);
            if (!bracket) result.Append(']');
        }
        for (int index = 0; index < pattern.Length; index++)
        {
            char c = pattern[index];
            if (!bracket && c == '[' && TryExpandComplementBracket(pattern, index, out var expanded, out var end))
            {
                result.Append(expanded); index = end;
            }
            else if (c == '%' && index + 1 < pattern.Length)
            {
                char code = pattern[++index];
                if (!bracket && code == 'b')
                {
                    result.Append('%').Append(code);
                    for (int n = 0; n < 2 && index + 1 < pattern.Length; n++) result.Append(pattern[++index]);
                }
                else if (IsAsciiPatternClass(code) && (!bracket || code is >= 'a' and <= 'z')) AppendClass(code);
                else result.Append('%').Append(code);
                if (bracket) firstBracket = false;
            }
            else
            {
                result.Append(c);
                if (!bracket && c == '[') { bracket = true; firstBracket = true; }
                else if (bracket && c == ']' && !firstBracket) bracket = false;
                else if (bracket && !(firstBracket && c == '^')) firstBracket = false;
            }
            if (result.Length > 4 * 1024 * 1024) throw new ScriptRuntimeException("expanded string pattern exceeds local limit.");
        }
        return result.ToString();
    }
}

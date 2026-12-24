using WattleScript.Interpreter;
using WattleScript.Interpreter.Interop;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class LocalLuaProxy(Table? metatable, long id)
    {
        internal readonly Table? Metatable = metatable;
        internal readonly long Id = id;
        internal DynValue Self;
    }

    private sealed class LocalLuaProxyDescriptor : IUserDataDescriptor
    {
        private readonly DynValue readIndex;
        private readonly DynValue writeIndex;
        private int indexDepth;

        internal LocalLuaProxyDescriptor(Script script)
        {
            readIndex = script.DoString("return function(target, key) return target[key] end");
            writeIndex = script.DoString("return function(target, key, value) target[key] = value end");
        }

        public string Name => "userdata";
        public Type Type => typeof(LocalLuaProxy);
        public string AsString(object obj) => $"userdata: 0x{((LocalLuaProxy)obj).Id:x}";
        public bool IsTypeCompatible(Type type, object obj) => type == typeof(LocalLuaProxy) && obj is LocalLuaProxy;

        private static bool IsIndexTarget(DynValue value) => value.Type == DataType.Table ||
            value.Type == DataType.UserData && value.UserData.Object is LocalLuaProxy;

        private void EnterIndex()
        {
            if (indexDepth >= 64) throw new ScriptRuntimeException("newproxy index chain exceeds local limit.");
            indexDepth++;
        }

        public DynValue Index(Script owner, object obj, DynValue index, bool isDirectIndexing)
        {
            var proxy = (LocalLuaProxy)obj;
            var method = proxy.Metatable?.Get("__index") ?? DynValue.Nil;
            EnterIndex();
            try
            {
                if (method.Type is DataType.Function or DataType.ClrFunction)
                    return owner.Call(method, proxy.Self, index).ToScalar();
                if (IsIndexTarget(method))
                    return owner.Call(readIndex, method, index).ToScalar();
                throw new ScriptRuntimeException("attempt to index a userdata value.");
            }
            finally { indexDepth--; }
        }

        public bool SetIndex(Script owner, object obj, DynValue index, DynValue value, bool isDirectIndexing)
        {
            var proxy = (LocalLuaProxy)obj;
            var method = proxy.Metatable?.Get("__newindex") ?? DynValue.Nil;
            EnterIndex();
            try
            {
                if (method.Type is DataType.Function or DataType.ClrFunction)
                {
                    owner.Call(method, proxy.Self, index, value);
                    return true;
                }
                if (IsIndexTarget(method))
                {
                    owner.Call(writeIndex, method, index, value);
                    return true;
                }
                return false;
            }
            finally { indexDepth--; }
        }

        public DynValue MetaIndex(Script owner, object obj, string metaname)
        {
            if (metaname is not ("__tostring" or "__call" or "__len" or "__eq" or "__lt" or "__le" or
                "__add" or "__sub" or "__mul" or "__div" or "__mod" or "__pow" or "__unm" or "__concat"))
                return DynValue.Nil;
            return ((LocalLuaProxy)obj).Metatable?.Get(metaname) ?? DynValue.Nil;
        }
    }

    private void InstallLuauNewProxy()
    {
        var descriptor = new LocalLuaProxyDescriptor(script);
        long nextProxyId = 0;
        script.Globals.Set("newproxy", DynValue.NewCallback((_, args) =>
        {
            bool withMeta = false;
            if (args.Count > 0 && !args[0].IsNil())
            {
                if (args[0].Type != DataType.Boolean) throw new ScriptRuntimeException("newproxy expects an optional boolean.");
                withMeta = args[0].Boolean;
            }
            var proxy = new LocalLuaProxy(withMeta ? new Table(script) : null, ++nextProxyId);
            proxy.Self = UserData.Create(proxy, descriptor);
            return proxy.Self;
        }));

        var original = script.Globals.Get("getmetatable");
        script.Globals.Set("getmetatable", DynValue.NewCallback((context, args) =>
        {
            if (args.Count == 0) throw new ScriptRuntimeException("getmetatable expects an argument.");
            if (args.Count > 0 && args[0].Type == DataType.UserData &&
                args[0].UserData.Object is LocalLuaProxy proxy)
            {
                if (proxy.Metatable is not { } meta) return DynValue.Nil;
                var protection = meta.Get("__metatable");
                return protection.IsNil() ? DynValue.NewTable(meta) : protection;
            }
            return original.Type == DataType.ClrFunction
                ? original.Callback.ClrCallback(context, args)
                : context.Call(original, args.GetArray(0));
        }));
    }
}

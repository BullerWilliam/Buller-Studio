using System.Runtime.CompilerServices;
using WattleScript.Interpreter;
using WattleScript.Interpreter.Interop;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class LocalCatalogSearchParams(Script owner)
    {
        internal readonly Script Owner = owner;
        internal readonly Dictionary<string, DynValue> Fields = new(StringComparer.Ordinal);
    }

    private readonly ConditionalWeakTable<Table, object> catalogEnumHandles = new();

    private bool IsCatalogEnumHandle(Table table) => catalogEnumHandles.TryGetValue(table, out _);

    private bool IsLocalCatalogSearchParams(DynValue value) => value.Type == DataType.UserData &&
        value.UserData.Object is LocalCatalogSearchParams parameters && parameters.Owner == script;

    private static ScriptRuntimeException CatalogParamsError(string message) => new($"CatalogSearchParams: {message}");

    private sealed class CatalogSearchParamsDescriptor(
        Dictionary<Table, string> enumTypes) : IUserDataDescriptor
    {
        public string Name => "CatalogSearchParams";
        public Type Type => typeof(LocalCatalogSearchParams);
        public string AsString(object obj) => "CatalogSearchParams";
        public bool IsTypeCompatible(Type type, object obj) => type == typeof(LocalCatalogSearchParams) && obj is LocalCatalogSearchParams;
        public DynValue MetaIndex(Script owner, object obj, string metaname) => DynValue.Nil;

        private static string Property(DynValue index)
        {
            if (index.Type != DataType.String) throw CatalogParamsError("expected a property name.");
            return index.String;
        }

        public DynValue Index(Script owner, object obj, DynValue index, bool direct)
        {
            var fields = ((LocalCatalogSearchParams)obj).Fields;
            if (fields.TryGetValue(Property(index), out var value)) return value;
            throw CatalogParamsError("unknown property.");
        }

        private bool IsEnumValue(DynValue value, string expected) => value.Type == DataType.Table &&
            enumTypes.TryGetValue(value.Table, out string? kind) && kind == expected;

        private DynValue EnumArray(Script owner, DynValue value, string expected)
        {
            if (value.Type != DataType.Table) throw CatalogParamsError("expected an enum item array.");
            var array = value.Table;
            int count = 0;
            foreach (var pair in array.Pairs)
            {
                if (++count > 256 || pair.Key.Type != DataType.Number || pair.Key.Number < 1 ||
                    pair.Key.Number > 256 || pair.Key.Number != Math.Truncate(pair.Key.Number) ||
                    !IsEnumValue(pair.Value, expected))
                    throw CatalogParamsError($"expected a dense array of {expected} items.");
            }
            var result = new Table(owner);
            for (int i = 1; i <= count; i++)
            {
                var item = array.Get(i);
                if (!IsEnumValue(item, expected)) throw CatalogParamsError("enum array contains a hole.");
                result.Set(i, item);
            }
            result.ReadOnly = true;
            return DynValue.NewTable(result);
        }

        public bool SetIndex(Script owner, object obj, DynValue index, DynValue value, bool direct)
        {
            var fields = ((LocalCatalogSearchParams)obj).Fields;
            string name = Property(index);
            if (!fields.ContainsKey(name)) throw CatalogParamsError("unknown property.");
            string? expected = name switch
            {
                "SortType" => "CatalogSortType",
                "SortAggregation" => "CatalogSortAggregation",
                "CategoryFilter" => "CatalogCategoryFilter",
                "SalesTypeFilter" => "SalesTypeFilter",
                "CreatorType" => "CreatorTypeFilter",
                _ => null
            };
            if (expected is not null)
            {
                if (!IsEnumValue(value, expected)) throw CatalogParamsError($"expected an {expected} item.");
            }
            else if (name is "AssetTypes" or "BundleTypes")
                value = EnumArray(owner, value, name == "AssetTypes" ? "AvatarAssetType" : "BundleType");
            else if (name is "SearchKeyword" or "CreatorName")
            {
                if (value.Type != DataType.String || value.String.Length > 4096)
                    throw CatalogParamsError("expected a local string of at most 4096 characters.");
            }
            else if (name == "IncludeOffSale")
            {
                if (value.Type != DataType.Boolean) throw CatalogParamsError("expected a boolean.");
            }
            else
            {
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < 0 ||
                    value.Number != Math.Truncate(value.Number))
                    throw CatalogParamsError("expected an exact nonnegative integer.");
                if (name == "Limit" && value.Number is not (10 or 28 or 30 or 60 or 120))
                    throw CatalogParamsError("Limit must be 10, 28, 30, 60 or 120.");
                if (name is "MinPrice" or "MaxPrice" && value.Number > int.MaxValue ||
                    name == "CreatorId" && value.Number > 9007199254740991d)
                    throw CatalogParamsError("number exceeds the local exact limit.");
            }
            fields[name] = value;
            return true;
        }
    }

    private void InstallCatalogSearchParams(Table enumTable)
    {
        var groups = new Dictionary<string, Table>(StringComparer.Ordinal);
        var enumTypes = new Dictionary<Table, string>(ReferenceEqualityComparer.Instance);
        void Group(string name, params (string Name, int Value)[] definitions)
        {
            var group = new Table(script);
            catalogEnumHandles.Add(group, new object());
            runtimeTypeTags.Add(group, new LuaXTypeTag("Enum"));
            var items = new List<DynValue>();
            foreach (var definition in definitions)
            {
                var item = new Table(script);
                catalogEnumHandles.Add(item, new object());
                runtimeTypeTags.Add(item, new LuaXTypeTag("EnumItem"));
                enumTypes.Add(item, name);
                item.Set("Name", DynValue.NewString(definition.Name));
                item.Set("Value", DynValue.NewNumber(definition.Value));
                item.Set("EnumType", DynValue.NewTable(group));
                item.ReadOnly = true;
                var dyn = DynValue.NewTable(item);
                group.Set(definition.Name, dyn);
                items.Add(dyn);
            }
            group.Set("GetEnumItems", DynValue.NewCallback((_, args) =>
            {
                var result = new Table(script);
                for (int i = 0; i < items.Count; i++) result.Set(i + 1, items[i]);
                return DynValue.NewTable(result);
            }));
            group.ReadOnly = true;
            enumTable.Set(name, DynValue.NewTable(group));
            groups.Add(name, group);
        }
        Group("AvatarAssetType",
            ("TShirt", 2), ("Hat", 8), ("Shirt", 11), ("Pants", 12),
            ("Head", 17), ("Face", 18), ("Gear", 19), ("Torso", 27),
            ("RightArm", 28), ("LeftArm", 29), ("LeftLeg", 30), ("RightLeg", 31),
            ("HairAccessory", 41), ("FaceAccessory", 42), ("NeckAccessory", 43), ("ShoulderAccessory", 44),
            ("FrontAccessory", 45), ("BackAccessory", 46), ("WaistAccessory", 47), ("ClimbAnimation", 48),
            ("FallAnimation", 50), ("IdleAnimation", 51), ("JumpAnimation", 52), ("RunAnimation", 53),
            ("SwimAnimation", 54), ("WalkAnimation", 55), ("EmoteAnimation", 61), ("TShirtAccessory", 64),
            ("ShirtAccessory", 65), ("PantsAccessory", 66), ("JacketAccessory", 67), ("SweaterAccessory", 68),
            ("ShortsAccessory", 69), ("LeftShoeAccessory", 70), ("RightShoeAccessory", 71), ("DressSkirtAccessory", 72),
            ("EyebrowAccessory", 76), ("EyelashAccessory", 77), ("MoodAnimation", 78), ("DynamicHead", 79),
            ("FaceMakeup", 88), ("LipMakeup", 89), ("EyeMakeup", 90), ("AvatarBackground", 92),
            ("SpawnEffect", 97));
        Group("BundleType",
            ("BodyParts", 1), ("Animations", 2), ("Shoes", 3), ("DynamicHead", 4),
            ("DynamicHeadAvatar", 5));
        Group("CatalogSortType",
            ("Relevance", 1), ("PriceHighToLow", 2), ("PriceLowToHigh", 3), ("MostFavorited", 5),
            ("RecentlyCreated", 6), ("Bestselling", 7));
        Group("CatalogSortAggregation",
            ("Past12Hours", 1), ("PastDay", 2), ("Past3Days", 3), ("PastWeek", 4),
            ("PastMonth", 5), ("AllTime", 6));
        Group("CatalogCategoryFilter",
            ("None", 1), ("Featured", 2), ("Collectibles", 3), ("CommunityCreations", 4),
            ("Premium", 5), ("Recommended", 6));
        Group("SalesTypeFilter",
            ("All", 1), ("Collectibles", 2), ("Premium", 3), ("TimedOptions", 4));
        Group("CreatorTypeFilter",
            ("User", 0), ("Group", 1), ("All", 2));
        DynValue EnumItem(string group, string name) => groups[group].Get(name);
        DynValue EmptyArray()
        {
            var table = new Table(script);
            table.ReadOnly = true;
            return DynValue.NewTable(table);
        }
        var descriptor = new CatalogSearchParamsDescriptor(enumTypes);
        var library = new Table(script);
        library.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 0) throw CatalogParamsError("new expects no arguments.");
            var parameters = new LocalCatalogSearchParams(script);
            var fields = parameters.Fields;
            fields["SearchKeyword"] = DynValue.NewString("");
            fields["MinPrice"] = DynValue.NewNumber(0);
            fields["MaxPrice"] = DynValue.NewNumber(int.MaxValue);
            fields["SortType"] = EnumItem("CatalogSortType", "Relevance");
            fields["SortAggregation"] = EnumItem("CatalogSortAggregation", "AllTime");
            fields["CategoryFilter"] = EnumItem("CatalogCategoryFilter", "None");
            fields["SalesTypeFilter"] = EnumItem("SalesTypeFilter", "All");
            fields["BundleTypes"] = EmptyArray();
            fields["AssetTypes"] = EmptyArray();
            fields["IncludeOffSale"] = DynValue.False;
            fields["CreatorName"] = DynValue.NewString("");
            fields["CreatorType"] = EnumItem("CreatorTypeFilter", "All");
            fields["CreatorId"] = DynValue.NewNumber(0);
            fields["Limit"] = DynValue.NewNumber(30);
            return UserData.Create(parameters, descriptor);
        }));
        library.ReadOnly = true;
        script.Globals.Set("CatalogSearchParams", DynValue.NewTable(library));
    }
}

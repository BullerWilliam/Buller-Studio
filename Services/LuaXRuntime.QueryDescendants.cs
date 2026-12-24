using System.Globalization;
using System.Text;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private enum QueryFilterKind { Class, Name, Tag, Property, Attribute }
    private sealed record QueryFilter(QueryFilterKind Kind, string Name, DynValue? Expected = null);
    private sealed record QueryStep(bool Direct, List<QueryFilter> Filters);

    private sealed class LocalDescendantQueryParser(string text)
    {
        private int position, termCount;
        private bool End => position >= text.Length;
        private char Current => End ? '\0' : text[position];

        private ScriptRuntimeException Error() => new($"QueryDescendants invalid or unsupported local selector at position {position + 1}.");
        private void Spaces() { while (!End && char.IsWhiteSpace(Current)) position++; }
        private bool Take(char character)
        {
            if (Current != character) return false;
            position++;
            return true;
        }

        private string Identifier()
        {
            int start = position;
            while (!End && (char.IsLetterOrDigit(Current) || Current is '_' or '-')) position++;
            if (position == start) throw Error();
            return text[start..position];
        }

        private DynValue Value()
        {
            Spaces();
            if (Current is '"' or '\'')
            {
                char quote = Current;
                position++;
                var result = new StringBuilder();
                while (!End)
                {
                    char c = Current;
                    position++;
                    if (c == quote) return DynValue.NewString(result.ToString());
                    if (c == '\\')
                    {
                        if (End || (Current != quote && Current != '\\')) throw Error();
                        c = Current;
                        position++;
                    }
                    result.Append(c);
                }
                throw Error();
            }
            int start = position;
            while (!End && Current != ']' && !char.IsWhiteSpace(Current)) position++;
            if (position == start) throw Error();
            var token = text[start..position];
            if (token == "true") return DynValue.True;
            if (token == "false") return DynValue.False;
            if (token == "nil") throw Error();
            if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number))
                return DynValue.NewNumber(number);
            if (!token.All(c => char.IsLetterOrDigit(c) || c is '_' or '-')) throw Error();
            return DynValue.NewString(token);
        }

        private QueryFilter Bracket()
        {
            Spaces();
            bool attribute = Take('$');
            string name = Identifier();
            Spaces();
            if (attribute && Take(']')) return new QueryFilter(QueryFilterKind.Attribute, name);
            if (!Take('=')) throw Error();
            DynValue value = Value();
            Spaces();
            if (!Take(']')) throw Error();
            return new QueryFilter(attribute ? QueryFilterKind.Attribute : QueryFilterKind.Property, name, value);
        }

        private List<QueryFilter> Compound()
        {
            var filters = new List<QueryFilter>();
            if (char.IsLetterOrDigit(Current) || Current == '_')
                filters.Add(new QueryFilter(QueryFilterKind.Class, Identifier()));
            while (!End)
            {
                if (Take('.')) filters.Add(new QueryFilter(QueryFilterKind.Tag, Identifier()));
                else if (Take('#')) filters.Add(new QueryFilter(QueryFilterKind.Name, Identifier()));
                else if (Take('[')) filters.Add(Bracket());
                else break;
                if (filters.Count > 32) throw Error();
            }
            termCount += filters.Count;
            if (filters.Count == 0 || termCount > 128) throw Error();
            return filters;
        }

        internal List<List<QueryStep>> Parse()
        {
            if (text.Length == 0 || text.Length > 4096) throw Error();
            var lists = new List<List<QueryStep>>();
            while (true)
            {
                Spaces();
                bool direct = Take('>') && !Take('>');
                Spaces();
                var chain = new List<QueryStep>();
                while (true)
                {
                    chain.Add(new QueryStep(direct, Compound()));
                    if (chain.Count > 16) throw Error();
                    Spaces();
                    if (End || Current == ',') break;
                    if (!Take('>')) throw Error();
                    direct = !Take('>');
                    Spaces();
                }
                lists.Add(chain);
                if (lists.Count > 32) throw Error();
                if (End) return lists;
                if (!Take(',')) throw Error();
            }
        }
    }

    private static bool QueryScalarEquals(DynValue value, DynValue expected) =>
        value.Type == expected.Type && value.Type switch
        {
            DataType.String => value.String == expected.String,
            DataType.Boolean => value.Boolean == expected.Boolean,
            DataType.Number => value.Number == expected.Number,
            _ => false
        };

    private bool MatchesLocalQuery(SceneNode node, Table instance, QueryFilter filter)
    {
        switch (filter.Kind)
        {
            case QueryFilterKind.Class:
                return IsA(node, filter.Name);
            case QueryFilterKind.Name:
                return ReadPendingAnimationString(node, "Name", node.Name) == filter.Name;
            case QueryFilterKind.Tag:
                return node.Tags.Contains(filter.Name);
            case QueryFilterKind.Attribute:
                return node.Attributes.TryGetValue(filter.Name, out var value) &&
                    (filter.Expected is null || QueryScalarEquals(AttributeValueToLua(value), filter.Expected.Value));
            case QueryFilterKind.Property:
                if (filter.Name is "Id" or "Type" || filter.Name.StartsWith("__", StringComparison.Ordinal)) return false;
                return filter.Expected is { } expected && QueryScalarEquals(instance.Get(filter.Name), expected);
            default:
                return false;
        }
    }

    private DynValue QueryLocalDescendants(SceneNode root, Table receiver, CallbackArguments args)
    {
        int index = SearchArgumentIndex(receiver, args);
        if (!IsLiveInstance(root, receiver) || args.Count != index + 1 || args[index].Type != DataType.String)
            throw new ScriptRuntimeException("QueryDescendants expects a live local Instance and a selector string.");
        var queries = new LocalDescendantQueryParser(args[index].String).Parse();
        SynchronizeInstances();
        var result = new Table(script);
        var returned = new HashSet<string>(StringComparer.Ordinal);
        int work = 0;
        foreach (var chain in queries)
        {
            var parents = new List<SceneNode> { root };
            foreach (var step in chain)
            {
                var matches = new List<SceneNode>();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (var parent in parents)
                {
                    IEnumerable<SceneNode> candidates = step.Direct ? parent.Children : GameProjectStore.Flatten(parent.Children);
                    foreach (var candidate in candidates)
                    {
                        if (++work > 100000) throw new ScriptRuntimeException("QueryDescendants exceeded the local traversal limit.");
                        if (seen.Add(candidate.Id) && instances.TryGetValue(candidate.Id, out var instance) &&
                            step.Filters.All(filter => MatchesLocalQuery(candidate, instance, filter))) matches.Add(candidate);
                    }
                }
                parents = matches;
                if (parents.Count == 0) break;
            }
            foreach (var node in parents)
                if (instances.TryGetValue(node.Id, out var instance) && returned.Add(node.Id))
                    result.Set(returned.Count, DynValue.NewTable(instance));
        }
        return DynValue.NewTable(result);
    }
}

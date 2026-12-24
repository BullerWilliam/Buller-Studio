using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<string,(string Text,int Start,int Length,bool Focused)>? localTextBoxSelectionReader;
    private Action<string,int,int>? localTextBoxSelectionWriter;
    private string? localTextBoxSelectionSignalOwner;
    private (int Cursor,int Anchor) localTextBoxSelectionSignalValue=(-1,-1);


    public void SetLocalTextBoxSelectionHost(Func<string,(string Text,int Start,int Length,bool Focused)>? reader,Action<string,int,int>? writer)
    {
        localTextBoxSelectionReader=reader;
        localTextBoxSelectionWriter=writer;
    }

    private static bool IsLocalTextBoxSelectionMember(SceneNode node,string name)=>node.Type=="TextBox"
        && (name.Equals("CursorPosition",StringComparison.OrdinalIgnoreCase) || name.Equals("SelectionStart",StringComparison.OrdinalIgnoreCase));

    private bool TryReadLocalTextBoxSelection(SceneNode node,out (string Text,int Start,int Length,bool Focused) selection)
    {
        selection=default;
        if(!instances.ContainsKey(node.Id) || localTextBoxSelectionReader is null) return false;
        SynchronizeInstances();
        if(!instances.ContainsKey(node.Id)) return false;
        selection=localTextBoxSelectionReader(node.Id);
        return IsValidLocalTextBoxSelection(selection);
    }

    private static bool IsValidLocalTextBoxSelection((string Text,int Start,int Length,bool Focused) selection)=>
        selection.Focused && selection.Text is not null && selection.Start>=0 && selection.Length>=0
        && selection.Start<=selection.Text.Length && selection.Length<=selection.Text.Length-selection.Start
        && LocalTextBoxBytePositions.ToBytePosition(selection.Text,selection.Start)>0
        && LocalTextBoxBytePositions.ToBytePosition(selection.Text,selection.Start+selection.Length)>0;

    private static (int Cursor,int Anchor) LocalTextBoxSelectionPositions((string Text,int Start,int Length,bool Focused) selection)
    {
        if(!IsValidLocalTextBoxSelection(selection))return (-1,-1);
        return (LocalTextBoxBytePositions.ToBytePosition(selection.Text,selection.Start+selection.Length),
            selection.Length==0?-1:LocalTextBoxBytePositions.ToBytePosition(selection.Text,selection.Start));
    }

    private void ResetLocalTextBoxSelectionSignals()
    {
        localTextBoxSelectionSignalOwner=null;
        localTextBoxSelectionSignalValue=(-1,-1);
    }

    private void PollLocalTextBoxSelectionChanges()
    {
        var previousOwner=localTextBoxSelectionSignalOwner;
        var previous=localTextBoxSelectionSignalValue;
        var nextOwner=focusedTextBoxIds.FirstOrDefault();
        var next=(-1,-1);
        if(nextOwner is not null && localTextBoxSelectionReader is not null
            && instances.ContainsKey(nextOwner) && FindScriptNode(nextOwner) is {Type:"TextBox"} target && IsAttached(target))
            next=LocalTextBoxSelectionPositions(localTextBoxSelectionReader(nextOwner));
        else nextOwner=null;
        localTextBoxSelectionSignalOwner=nextOwner;
        localTextBoxSelectionSignalValue=next;
        if(previousOwner!=nextOwner && previousOwner is not null)
            DispatchLocalTextBoxSelectionChange(previousOwner,previous,(-1,-1));
        if(nextOwner is not null)
            DispatchLocalTextBoxSelectionChange(nextOwner,previousOwner==nextOwner?previous:(-1,-1),next);
    }

    private void DispatchLocalTextBoxSelectionChange(string owner,(int Cursor,int Anchor) before,(int Cursor,int Anchor) after)
    {
        if(before==after || !instances.ContainsKey(owner) || FindScriptNode(owner) is not {Type:"TextBox"} node)return;
        void Emit(string property)
        {
            if(!instances.ContainsKey(owner))return;
            FirePropertyChangedSignal(node,property);
            if(instances.ContainsKey(owner))FireValueChanged(node,DynValue.NewString(property));
        }
        if(before.Cursor!=after.Cursor)Emit("CursorPosition");
        if(before.Anchor!=after.Anchor)Emit("SelectionStart");
    }

    private DynValue GetLocalTextBoxSelectionProperty(SceneNode node,string name)
    {
        if(!TryReadLocalTextBoxSelection(node,out var selection)) return DynValue.NewNumber(-1);
        var position=name.Equals("CursorPosition",StringComparison.OrdinalIgnoreCase)
            ? LocalTextBoxBytePositions.ToBytePosition(selection.Text,selection.Start+selection.Length)
            : selection.Length==0?-1:LocalTextBoxBytePositions.ToBytePosition(selection.Text,selection.Start);
        return DynValue.NewNumber(position);
    }

    private DynValue SetLocalTextBoxSelectionProperty(SceneNode node,string name,DynValue value)
    {
        var cursorProperty=name.Equals("CursorPosition",StringComparison.OrdinalIgnoreCase);
        if(value.Type!=DataType.Number || !double.IsFinite(value.Number) || value.Number!=Math.Truncate(value.Number)
            || value.Number>int.MaxValue || (value.Number<1 && (cursorProperty || value.Number!=-1)))
            throw new ScriptRuntimeException("TextBox selection requires a valid integral UTF-8 byte position.");
        if(localTextBoxSelectionWriter is null || !TryReadLocalTextBoxSelection(node,out var selection)) return DynValue.Nil;
        var cursor=selection.Start+selection.Length;
        var anchor=selection.Length==0?-1:selection.Start;
        if(!cursorProperty && value.Number==-1) anchor=-1;
        else
        {
            if(!LocalTextBoxBytePositions.TryToUtf16(selection.Text,(int)value.Number,out var index))
                throw new ScriptRuntimeException("TextBox selection position is outside the text or splits a UTF-8 character.");
            if(cursorProperty) cursor=index;
            else anchor=index;
        }
        var start=anchor<0?cursor:Math.Min(cursor,anchor);
        var length=anchor<0?0:Math.Abs(cursor-anchor);
        if(start!=selection.Start || length!=selection.Length) localTextBoxSelectionWriter(node.Id,start,length);
        return DynValue.Nil;
    }
}

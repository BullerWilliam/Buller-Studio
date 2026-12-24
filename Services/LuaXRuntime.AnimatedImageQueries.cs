using System.Globalization;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalAnimatedImageQueries(Table provider)
    {
        provider.Set("GetAnimatedImageClipsAsync",DynValue.NewCallback((_,args)=>
        {
            ReadLocalGifQuery(provider,args,1,out var index);
            var result=new Table(script);
            result.Set(1,DynValue.NewString("Default"));
            return DynValue.NewTable(result);
        }));
        provider.Set("GetAnimatedImageClipFramesAsync",DynValue.NewCallback((_,args)=>
        {
            var clip=ReadLocalGifQuery(provider,args,2,out var index);
            ValidateLocalGifClipName(args[index+1]);
            var result=new Table(script);
            for(var i=0;i<clip.Frames.Length;i++)
            {
                var frame=new Table(script);
                frame.Set("FrameName",DynValue.NewString((i+1).ToString(CultureInfo.InvariantCulture)));
                frame.Set("Duration",DynValue.NewNumber(clip.Frames[i].Duration));
                result.Set(i+1,DynValue.NewTable(frame));
            }
            return DynValue.NewTable(result);
        }));
        provider.Set("GetAnimatedImageFrameIndexAtTimeAsync",DynValue.NewCallback((_,args)=>
        {
            var clip=ReadLocalGifQuery(provider,args,3,out var index);
            ValidateLocalGifClipName(args[index+1]);
            var time=args[index+2];
            if(time.Type!=DataType.Number||!double.IsFinite(time.Number))
                throw new ScriptRuntimeException("Expected a finite GIF time position.");
            return DynValue.NewNumber(clip.FrameIndex(Math.Clamp(time.Number,0,clip.Duration))+1);
        }));
    }

    private LocalGifClip ReadLocalGifQuery(Table provider,CallbackArguments args,int count,out int index)
    {
        index=GetServiceMethodArgumentIndex(provider,args);
        if(args.Count!=index+count||args[index].Type!=DataType.Table||
           !uriContents.TryGetValue(args[index].Table,out var content)||
           string.IsNullOrEmpty(content.Uri))
            throw new ScriptRuntimeException("Animated image queries require a registered local GIF Content.");
        return LocalGifAnimation.Load(project,content.Uri)
            ??throw new ScriptRuntimeException("The registered local GIF could not be decoded; remote content is unsupported.");
    }

    private static void ValidateLocalGifClipName(DynValue name)
    {
        if(name.Type!=DataType.String||name.String is not ("Default" or "default"))
            throw new ScriptRuntimeException("The local GIF has only the Default clip.");
    }
}

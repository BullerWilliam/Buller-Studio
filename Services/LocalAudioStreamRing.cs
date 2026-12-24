namespace BullerStudio.Services;

internal sealed class LocalAudioStreamRing
{
    internal const int BytesPerFramePerChannel=4;
    private readonly byte[][] data;
    private int head;
    internal int Capacity {get;}
    internal int Channels=>data.Length;
    internal int Count {get;private set;}
    internal int Space=>Capacity-Count;
    internal LocalAudioStreamRing(int channels,int capacity)
    {
        if(channels is <1 or >12||capacity is <1 or >16384)throw new ArgumentOutOfRangeException();
        Capacity=capacity;
        data=Enumerable.Range(0,channels).Select(_=>new byte[checked(capacity*BytesPerFramePerChannel)]).ToArray();
    }
    private void Drop(int frames)
    {
        frames=Math.Min(frames,Count);
        head=(head+frames)%Capacity;Count-=frames;
    }
    internal void Discard(int frames)=>Drop(Math.Max(0,frames));
    internal int Write(byte[][] input,int frames,bool dropOldest=false)
    {
        int inputOffset=0;
        if(dropOldest)
        {
            inputOffset=Math.Max(0,frames-Capacity);
            frames-=inputOffset;
            Drop(Math.Max(0,frames-Space));
        }
        else frames=Math.Min(frames,Space);
        if(frames<=0)return 0;
        int tail=(head+Count)%Capacity;
        int first=Math.Min(frames,Capacity-tail);
        int rest=frames-first;
        for(int channel=0;channel<Channels;channel++)
        {
            Buffer.BlockCopy(input[channel],inputOffset*4,data[channel],tail*4,first*4);
            if(rest>0)Buffer.BlockCopy(input[channel],(inputOffset+first)*4,data[channel],0,rest*4);
        }
        Count+=frames;return frames;
    }
    internal int Read(byte[][] target,int frames,bool consume)
    {
        frames=Math.Min(frames,Count);
        if(frames<=0)return 0;
        int first=Math.Min(frames,Capacity-head);
        int rest=frames-first;
        for(int channel=0;channel<Channels;channel++)
        {
            Buffer.BlockCopy(data[channel],head*4,target[channel],0,first*4);
            if(rest>0)Buffer.BlockCopy(data[channel],0,target[channel],first*4,rest*4);
        }
        if(consume)Drop(frames);
        return frames;
    }
}

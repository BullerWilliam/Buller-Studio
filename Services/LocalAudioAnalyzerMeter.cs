using System.Buffers.Binary;

namespace BullerStudio.Services;

internal sealed class LocalAudioAnalyzerMeter
{
    private readonly float[][]? history;
    private readonly int window;
    private readonly int channels;
    private int head,count;
    private double[]? spectrum;
    internal double Peak {get;private set;}
    internal double Rms {get;private set;}
    internal LocalAudioAnalyzerMeter(int channels,int window,bool spectrumEnabled,double peak=0,double rms=0)
    {
        if(channels is <1 or >12||window is not (256 or 1024 or 4096))throw new ArgumentOutOfRangeException();
        this.channels=channels;this.window=window;Peak=peak;Rms=rms;
        if(spectrumEnabled)history=Enumerable.Range(0,channels).Select(_=>new float[window]).ToArray();
    }
    internal void Receive(byte[][] buffers,int frames)
    {
        if(frames<=0||buffers.Length!=channels||buffers.Any(b=>b.Length<frames*4))return;
        double peak=0,sum=0;
        for(int frame=0;frame<frames;frame++)
        {
            for(int channel=0;channel<channels;channel++)
            {
                float value=BitConverter.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(buffers[channel].AsSpan(frame*4,4)));
                if(!float.IsFinite(value))value=0;
                peak=Math.Max(peak,Math.Abs((double)value));sum+=(double)value*value;
                if(history is not null)history[channel][head]=value;
            }
            if(history is not null){head=(head+1)%window;count=Math.Min(window,count+1);}
        }
        Peak=peak;Rms=Math.Sqrt(sum/(frames*channels));spectrum=null;
    }
    internal IReadOnlyList<double> Spectrum()
    {
        if(history is null||count==0)return [];
        if(spectrum is not null)return spectrum;
        var power=new double[window/2+1];
        var real=new double[window];var imaginary=new double[window];
        var start=(head-count+window)%window;
        foreach(var channel in history)
        {
            Array.Clear(real);Array.Clear(imaginary);
            for(int i=0;i<count;i++)real[i]=channel[(start+i)%window];
            Transform(real,imaginary);
            for(int i=0;i<power.Length;i++)
                power[i]+=(real[i]*real[i]+imaginary[i]*imaginary[i])*(i==0||i==window/2?1:2);
        }
        var scale=(double)window*window*channels;
        spectrum=power.Select(value=>Math.Sqrt(value/scale)).ToArray();
        return spectrum;
    }
    private static void Transform(double[] real,double[] imaginary)
    {
        int n=real.Length;
        for(int i=1,j=0;i<n;i++)
        {
            int bit=n>>1;for(; (j&bit)!=0;bit>>=1)j^=bit;
            j^=bit;
            if(i<j){(real[i],real[j])=(real[j],real[i]);(imaginary[i],imaginary[j])=(imaginary[j],imaginary[i]);}
        }
        for(int length=2;length<=n;length<<=1)
        {
            double angle=-2*Math.PI/length,stepReal=Math.Cos(angle),stepImaginary=Math.Sin(angle);
            for(int i=0;i<n;i+=length)
            {
                double twiddleReal=1,twiddleImaginary=0;
                for(int offset=0;offset<length/2;offset++)
                {
                    int even=i+offset,odd=even+length/2;
                    double a=real[even],b=imaginary[even],c=real[odd]*twiddleReal-imaginary[odd]*twiddleImaginary,d=real[odd]*twiddleImaginary+imaginary[odd]*twiddleReal;
                    real[even]=a+c;imaginary[even]=b+d;real[odd]=a-c;imaginary[odd]=b-d;
                    (twiddleReal,twiddleImaginary)=(twiddleReal*stepReal-twiddleImaginary*stepImaginary,twiddleReal*stepImaginary+twiddleImaginary*stepReal);
                }
            }
        }
    }
}

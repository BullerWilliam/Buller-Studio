using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalAudioFilterMath
{
    public static double GainAt(LocalAudioGraphData data,double frequency)
    {
        if(data.Bypass)return 0;
        double cutoff=data.GetDynamicsNumber("AudioFilter","Frequency");
        double q=data.GetDynamicsNumber("AudioFilter","Q");
        double gain=data.GetDynamicsNumber("AudioFilter","Gain");
        double r=Math.Clamp(frequency/cutoff,0,1e8);
        double square=r*r;
        double denominator=Math.Sqrt((1-square)*(1-square)+square/(q*q));
        double low=1/denominator,high=square/denominator;
        double a=Math.Pow(10,gain/40);
        double Magnitude(double real,double imaginary)=>Math.Sqrt(real*real+imaginary*imaginary);
        double magnitude=data.FilterType switch
        {
            "Lowpass6dB"=>1/Math.Sqrt(1+square),
            "Lowpass12dB"=>low,
            "Lowpass24dB"=>low*low,
            "Lowpass48dB"=>Math.Pow(low,4),
            "Highpass12dB"=>high,
            "Highpass24dB"=>high*high,
            "Highpass48dB"=>Math.Pow(high,4),
            "Bandpass"=>r/q/denominator,
            "Notch"=>Math.Abs(1-square)/denominator,
            "Peak"=>Magnitude(1-square,a*r/q)/Magnitude(1-square,r/(a*q)),
            "LowShelf"=>a*Magnitude(a-square,Math.Sqrt(2*a)*r)/Magnitude(1-a*square,Math.Sqrt(2*a)*r),
            "HighShelf"=>a*Magnitude(1-a*square,Math.Sqrt(2*a)*r)/Magnitude(a-square,Math.Sqrt(2*a)*r),
            _=>1
        };
        return 20*Math.Log10(Math.Max(magnitude,1e-8));
    }
}

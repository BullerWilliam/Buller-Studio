using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalSpatialAudioMath
{
    public static double Evaluate(SortedDictionary<double,double> curve,double x,double fallback)
    {
        if (curve.Count==0) return fallback;
        var previous=curve.First();
        if (x<=previous.Key) return previous.Value;
        foreach(var next in curve.Skip(1))
        {
            if(x<=next.Key) return previous.Value+(next.Value-previous.Value)*(x-previous.Key)/(next.Key-previous.Key);
            previous=next;
        }
        return previous.Value;
    }
    public static double Compute(LocalSpatialAudioData emitter,float[] emitterFrame,LocalSpatialAudioData listener,float[] listenerFrame)
    {
        if (emitter.AudioInteractionGroup!=listener.AudioInteractionGroup || !CFrameDirection.IsRigid(emitterFrame) || !CFrameDirection.IsRigid(listenerFrame)) return 0;
        var direction=new Vector3(listenerFrame[0]-emitterFrame[0],listenerFrame[1]-emitterFrame[1],listenerFrame[2]-emitterFrame[2]);
        double distance=Math.Sqrt((double)direction.X*direction.X+(double)direction.Y*direction.Y+(double)direction.Z*direction.Z);
        if (!double.IsFinite(distance)) return 0;
        double Angle(float[] frame,int sign) => distance==0?0:Math.Acos(Math.Clamp(sign*(-frame[5]*direction.X-frame[8]*direction.Y-frame[11]*direction.Z)/distance,-1,1))*180/Math.PI;
        double emitterDistance;
        if(emitter.DistanceAttenuationMode=="Custom")
            emitterDistance=Evaluate(emitter.Distance,distance,1/Math.Max(1,distance));
        else
        {
            var min=emitter.DistanceAttenuationBounds[0];var max=emitter.DistanceAttenuationBounds[1];
            double linear=distance<=min?1:distance>=max?0:1-(distance-min)/(max-min);
            double inverse=distance<=min?1:distance>=max?0:Math.Max(min,0.0001)/distance;
            emitterDistance=emitter.DistanceAttenuationMode switch
            {
                "Linear"=>linear,"LinearSquared"=>linear*linear,"Inverse"=>inverse,"InverseTapered"=>Math.Min(inverse,linear*linear),_=>0
            };
        }
        return Math.Clamp(emitterDistance*Evaluate(listener.Distance,distance,1)*Evaluate(emitter.Angle,Angle(emitterFrame,1),1)*Evaluate(listener.Angle,Angle(listenerFrame,-1),1),0,1);
    }
}

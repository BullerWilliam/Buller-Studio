using BullerStudio.Models;

namespace BullerStudio.Services;

internal sealed class LocalPath2DGeometry
{
    private const int Steps=32;
    private readonly record struct Point(double X,double Y)
    {
        public static Point operator+(Point a,Point b)=>new(a.X+b.X,a.Y+b.Y);
        public static Point operator-(Point a,Point b)=>new(a.X-b.X,a.Y-b.Y);
        public static Point operator*(double t,Point p)=>new(t*p.X,t*p.Y);
        public double Magnitude=>Math.Sqrt(X*X+Y*Y);
    }
    private readonly record struct Segment(Point A,Point B,Point C,Point D)
    {
        public Point Sample(double t)
        {
            double u=1-t;
            return (u*u*u)*A+(3*u*u*t)*B+(3*u*t*t)*C+(t*t*t)*D;
        }
        public Point Derivative(double t)
        {
            double u=1-t;
            return (3*u*u)*(B-A)+(6*u*t)*(C-B)+(3*t*t)*(D-C);
        }
        public double Integrate(double a,double b)
        {
            double half=(b-a)/2,middle=(a+b)/2;
            return half*(.5688888888888889*Derivative(middle).Magnitude
                +.47862867049936647*(Derivative(middle-half*.5384693101056831).Magnitude+Derivative(middle+half*.5384693101056831).Magnitude)
                +.23692688505618908*(Derivative(middle-half*.906179845938664).Magnitude+Derivative(middle+half*.906179845938664).Magnitude));
        }
    }
    private readonly Segment[] segments;
    private readonly Point? first;
    private readonly double thickness;
    private double[]? lengths;
    internal LocalPath2DGeometry(Path2DData data,double width,double height)
    {
        Point Resolve(float[] value)
        {
            if(value.Length!=4||value.Any(v=>!float.IsFinite(v)))throw new ArgumentException("Invalid control point.");
            var p=new Point(value[0]*width+value[1],value[2]*height+value[3]);
            if(Math.Abs(p.X)>100000000||Math.Abs(p.Y)>100000000)throw new ArgumentException("Local path coordinates exceed the supported bounds.");
            return p;
        }
        thickness=data.Thickness;
        first=data.Points.Count==0?null:Resolve(data.Points[0].Position);
        int count=Math.Max(0,data.Points.Count-1)+(data.Closed&&data.Points.Count>=3?1:0);
        segments=new Segment[count];
        for(int i=0;i<count;i++)
        {
            var a=data.Points[i];var b=data.Points[(i+1)%data.Points.Count];
            var p=Resolve(a.Position);var q=Resolve(b.Position);
            segments[i]=new(p,p+Resolve(a.RightTangent),q+Resolve(b.LeftTangent),q);
        }
    }
    private double[] Lengths
    {
        get
        {
            if(lengths is not null)return lengths;
            lengths=new double[segments.Length*Steps+1];
            for(int i=0;i<segments.Length;i++)
                for(int j=0;j<Steps;j++)
                {
                    int n=i*Steps+j;
                    lengths[n+1]=lengths[n]+segments[i].Integrate((double)j/Steps,(double)(j+1)/Steps);
                }
            return lengths;
        }
    }
    internal double Length=>Lengths[^1];
    internal double ArcParameter(double t)
    {
        if(t<=0||t>=1||Length<=1e-12)return t;
        var samples=Lengths;
        double target=t*samples[^1];
        int low=1,high=samples.Length-1;
        while(low<high)
        {
            int middle=(low+high)/2;
            if(samples[middle]<target)low=middle+1;else high=middle;
        }
        int interval=low-1,segment=interval/Steps;
        double a=(double)(interval%Steps)/Steps,b=a+1d/Steps,remaining=target-samples[interval];
        double left=a,right=b;
        for(int step=0;step<24;step++)
        {
            double m=(left+right)/2;
            if(segments[segment].Integrate(a,m)<remaining)left=m;else right=m;
        }
        return (segment+(left+right)/2)/segments.Length;
    }
    internal float[] Tangent(double t)
    {
        int i=Math.Min(segments.Length-1,(int)Math.Floor(t*segments.Length));
        double u=t*segments.Length-i;
        var derivative=segments[i].Derivative(u);
        if(derivative.Magnitude<=1e-12)
        {
            double nearby=u>=1?Math.Max(0,u-1e-6):Math.Min(1,u+1e-6);
            derivative=segments[i].Derivative(nearby);
        }
        double magnitude=derivative.Magnitude;
        return magnitude>1e-12?[(float)(derivative.X/magnitude),(float)(derivative.Y/magnitude)]:[0,0];
    }
    internal float[] Bounds()
    {
        if(first is not {} p)return [0,0,0,0];
        double minX=p.X,minY=p.Y,maxX=p.X,maxY=p.Y;
        void Include(Point v)
        {
            minX=Math.Min(minX,v.X);minY=Math.Min(minY,v.Y);
            maxX=Math.Max(maxX,v.X);maxY=Math.Max(maxY,v.Y);
        }
        foreach(var segment in segments)
        {
            Include(segment.A);Include(segment.D);
            void Extrema(double p0,double p1,double p2,double p3)
            {
                double a=-p0+3*p1-3*p2+p3,b=2*(p0-2*p1+p2),c=p1-p0;
                void Root(double t){if(t>0&&t<1)Include(segment.Sample(t));}
                if(Math.Abs(a)<1e-12)
                {
                    if(Math.Abs(b)>1e-12)Root(-c/b);
                    return;
                }
                double discriminant=b*b-4*a*c;
                if(discriminant<0)return;
                double root=Math.Sqrt(discriminant);
                Root((-b-root)/(2*a));Root((-b+root)/(2*a));
            }
            Extrema(segment.A.X,segment.B.X,segment.C.X,segment.D.X);
            Extrema(segment.A.Y,segment.B.Y,segment.C.Y,segment.D.Y);
        }
        double half=Math.Clamp(thickness,0,100)/2;
        return [(float)(minX-half),(float)(minY-half),(float)(maxX+half),(float)(maxY+half)];
    }
}

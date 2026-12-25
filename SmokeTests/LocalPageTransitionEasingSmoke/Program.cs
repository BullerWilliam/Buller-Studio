using BullerStudio.Services;
static void Near(double a,double b,string name){if(Math.Abs(a-b)>1e-6)throw new Exception($"{name}: {a} != {b}");}
Near(LocalPageTransitionGeometry.Ease(0,"Cubic","Out"),0,"start");
Near(LocalPageTransitionGeometry.Ease(1,"Cubic","Out"),1,"end");
var linear=LocalPageTransitionGeometry.Ease(.5,"Linear","In");
var cubic=LocalPageTransitionGeometry.Ease(.5,"Cubic","In");
if(linear != .5 || cubic >= .5) throw new Exception("nonlinear cubic");
if(LocalPageTransitionGeometry.Ease(.5,"Cubic","Out") <= .5) throw new Exception("out direction");
if(LocalPageTransitionGeometry.Ease(.5,"Cubic","InOut") != .5) throw new Exception("inout midpoint");
var back=LocalPageTransitionGeometry.Ease(.5,"Back","Out");
if(back<=1 || LocalPageTransitionGeometry.Offset(back,1,200,100,false,false).X<=200) throw new Exception("Back overshoot lost in geometry");
foreach(var style in new[]{"Linear","Sine","Back","Bounce","Quad","Quart","Quint","Elastic","Exponential","Circular","Cubic"})
foreach(var direction in new[]{"In","Out","InOut"})
{
    Near(LocalPageTransitionGeometry.Ease(0,style,direction),0,style+" start");
    Near(LocalPageTransitionGeometry.Ease(1,style,direction),1,style+" finish");
    for(int i=1;i<100;i++)if(!double.IsFinite(LocalPageTransitionGeometry.Ease(i/100.0,style,direction)))throw new Exception("Nonfinite easing");
}
Console.WriteLine("LOCAL_PAGE_TRANSITION_EASING_OK");

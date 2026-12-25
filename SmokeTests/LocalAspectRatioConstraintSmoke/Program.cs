using BullerStudio.Services;
static void Near(double a,double b,string name){if(Math.Abs(a-b)>1e-6)throw new Exception($"{name}: {a} != {b}");}
var width=LocalAspectRatioGeometry.Fit(100,50,300,200,2,"FitWithinMaxSize","Width");
Near(width.Width,100,"fit width"); Near(width.Height,50,"fit height");
var parent=LocalAspectRatioGeometry.Fit(100,50,300,200,2,"ScaleWithParentSize","Width");
Near(parent.Width,300,"parent width"); Near(parent.Height,150,"parent height");
var height=LocalAspectRatioGeometry.Fit(100,50,300,200,2,"ScaleWithParentSize","Height");
Near(height.Width,300,"height width clamp"); Near(height.Height,150,"height clamp");
var invalid=LocalAspectRatioGeometry.Fit(100,50,300,200,0,"ScaleWithParentSize","Width");
Near(invalid.Width,100,"invalid width"); Near(invalid.Height,50,"invalid height");
Console.WriteLine("LOCAL_ASPECT_RATIO_CONSTRAINT_OK");

using BullerStudio.Services;
RepresentedColorKeypoint[] a=[new(0,0,0,0),new(.5f,.2f,.4f,.6f),new(1,1,1,1)];
RepresentedColorKeypoint[] b=[new(0,0,0,0),new(.5f,.2f,.4f,.6f),new(1,1,1,1)];
if(!ColorSequenceEquality.Equal(a,b))throw new Exception("Equal components");
foreach(var changed in new RepresentedColorKeypoint[][] {
    [new(0,0,0,0),new(1,1,1,1)], [new(0,0,0,0),new(.25f,.2f,.4f,.6f),new(1,1,1,1)],
    [new(0,0,0,0),new(.5f,.3f,.4f,.6f),new(1,1,1,1)], [new(0,0,0,0),new(.5f,.2f,.3f,.6f),new(1,1,1,1)],
    [new(0,0,0,0),new(.5f,.2f,.4f,.5f),new(1,1,1,1)], [new(1,1,1,1),new(.5f,.2f,.4f,.6f),new(0,0,0,0)]})
    if(ColorSequenceEquality.Equal(a,changed))throw new Exception("Different ordered points");
if(!ColorSequenceEquality.Equal([new(0,-0f,0,0)],[new(0,0,0,0)]))throw new Exception("Signed zero");
if(ColorSequenceEquality.Equal([new(0,float.NaN,0,0)],[new(0,float.NaN,0,0)]))throw new Exception("NaN");
Console.WriteLine("COLOR_SEQUENCE_EQUALITY_MATH_OK");

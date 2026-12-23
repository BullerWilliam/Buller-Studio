using BullerStudio.Models;
using BullerStudio.Services;
ParticleNumberKeypoint[] a=[new(0,0),new(.5f,.5f,.125f),new(1,1)];
ParticleNumberKeypoint[] b=[new(0,0),new(.5f,.5f,.125f),new(1,1)];
if(!NumberSequenceEquality.Equal(a,b))throw new Exception("Equal components");
foreach(var changed in new ParticleNumberKeypoint[][] {
    [new(0,0),new(1,1)], [new(0,0),new(.25f,.5f,.125f),new(1,1)],
    [new(0,0),new(.5f,.75f,.125f),new(1,1)], [new(0,0),new(.5f,.5f,.25f),new(1,1)],
    [new(1,1),new(.5f,.5f,.125f),new(0,0)]})
    if(NumberSequenceEquality.Equal(a,changed))throw new Exception("Different ordered points");
if(!NumberSequenceEquality.Equal([new(0,-0f)],[new(0,0f)]))throw new Exception("Signed zero");
if(NumberSequenceEquality.Equal([new(0,float.NaN)],[new(0,float.NaN)]))throw new Exception("NaN");
Console.WriteLine("NUMBER_SEQUENCE_EQUALITY_MATH_OK");

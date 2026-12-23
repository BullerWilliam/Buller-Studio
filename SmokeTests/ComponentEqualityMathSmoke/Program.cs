using BullerStudio.Services;
if(!ComponentEquality.Equal([.25f,12],[.25f,12]))throw new Exception("Equal pair");
if(!ComponentEquality.Equal([.25f,12,.5f,-8],[.25f,12,.5f,-8]))throw new Exception("Equal quartet");
if(!ComponentEquality.Equal([-0f,0],[0,0]))throw new Exception("Signed zero");
foreach(var changed in new float[][] {[.25f,12], [.5f,12,.5f,-8],[.25f,13,.5f,-8],[.25f,12,.75f,-8],[.25f,12,.5f,-9]})
    if(ComponentEquality.Equal([.25f,12,.5f,-8],changed))throw new Exception("Different components");
if(ComponentEquality.Equal([float.NaN,0],[float.NaN,0]) || ComponentEquality.Equal([float.PositiveInfinity,0],[float.PositiveInfinity,0]))throw new Exception("Nonfinite");
if(ComponentEquality.Equal([0],[0])||ComponentEquality.Equal([],[]))throw new Exception("Invalid length");
Console.WriteLine("COMPONENT_EQUALITY_MATH_OK");

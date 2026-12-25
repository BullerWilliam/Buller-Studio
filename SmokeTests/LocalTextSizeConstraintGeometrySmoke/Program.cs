using BullerStudio.Services;
var normal=LocalTextSizeConstraintGeometry.Bounds(8,24);if(normal!=(8,24))throw new Exception("normal bounds");
var reversed=LocalTextSizeConstraintGeometry.Bounds(40,10);if(reversed!=(40,40))throw new Exception("reversed bounds");
if(LocalTextSizeConstraintGeometry.Clamp(4,8,24)!=8||LocalTextSizeConstraintGeometry.Clamp(30,8,24)!=24)throw new Exception("clamp");
Console.WriteLine("LOCAL_TEXT_SIZE_CONSTRAINT_GEOMETRY_OK");

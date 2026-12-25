using BullerStudio.Services;
var horizontal=LocalPageTransitionGeometry.Offset(.25,1,200,100,false,false);
var horizontalIn=LocalPageTransitionGeometry.Offset(.25,1,200,100,false,true);
var vertical=LocalPageTransitionGeometry.Offset(.25,-1,200,100,true,false);
if(Math.Abs(horizontal.X-50)>0.001||Math.Abs(horizontal.Y)>0.001||Math.Abs(horizontalIn.X-150)>0.001||Math.Abs(vertical.X)>0.001||Math.Abs(vertical.Y+25)>0.001)throw new Exception("Transition geometry axis or direction is incorrect.");
Console.WriteLine("LOCAL_PAGE_TRANSITION_GEOMETRY_OK");

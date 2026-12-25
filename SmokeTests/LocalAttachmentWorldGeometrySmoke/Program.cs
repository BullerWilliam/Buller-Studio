using BullerStudio.Services;
var world=LocalAttachmentWorldGeometry.Resolve([10,20,30],[0,0,90],[1,0,0]);if(Math.Abs(world[0]-10)>1e-5||Math.Abs(world[1]-21)>1e-5||Math.Abs(world[2]-30)>1e-5)throw new Exception("rotated attachment world location");Console.WriteLine("LOCAL_ATTACHMENT_WORLD_GEOMETRY_OK");

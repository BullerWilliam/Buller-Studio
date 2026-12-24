using System.Numerics;
using BullerStudio.Services;

namespace BullerStudio.Models;

public sealed class LocalAccoutrementData
{
    public static readonly string[] CommonProperties=["AttachmentPoint","AttachmentPos","AttachmentRight","AttachmentUp","AttachmentForward"];
    public float[] Frame {get;set;}=SceneNode.IdentityCFrame();
    public string AccessoryType {get;set;}="Unknown";
    public static bool IsAccoutrement(SceneNode? node)=>node?.Type is "Accessory" or "Accoutrement";
    public static string[] Properties(SceneNode node)=>node.Type=="Accessory"?[..CommonProperties,"AccessoryType"]:CommonProperties;
    public static float[] Vector(float[] frame,string name)=>name switch
    {
        "AttachmentPos"=>frame[..3],
        "AttachmentRight"=>[frame[3],frame[6],frame[9]],
        "AttachmentUp"=>[frame[4],frame[7],frame[10]],
        "AttachmentForward"=>[-frame[5],-frame[8],-frame[11]],
        _=>[0,0,0]
    };
    public bool TrySetVector(string name,float[] vector)
    {
        if(vector.Length!=3||!vector.All(float.IsFinite)||!CFrameDirection.IsRigid(Frame))return false;
        if(name=="AttachmentPos"){Frame=[..vector,..Frame[3..]];return true;}
        var v=new Vector3(vector[0],vector[1],vector[2]);
        float[] frame;
        if(name=="AttachmentForward")
        {
            var up=new Vector3(Frame[4],Frame[7],Frame[10]);
            if(!CFrameDirection.TryLook(new Vector3(Frame[0],Frame[1],Frame[2]),v,up,false,out frame))return false;
        }
        else if(name is "AttachmentRight" or "AttachmentUp")
        {
            if(!AttachmentFrameMath.TryWithAxis(Frame,v,name=="AttachmentUp",out frame))return false;
        }
        else return false;
        Frame=frame;return true;
    }
}

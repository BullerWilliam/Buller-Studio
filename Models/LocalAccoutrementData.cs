namespace BullerStudio.Models;

public sealed class LocalAccoutrementData
{
    public static readonly string[] CommonProperties=["AttachmentPoint","AttachmentPos","AttachmentRight","AttachmentUp","AttachmentForward"];
    public float[] Frame {get;set;}=SceneNode.IdentityCFrame();
    public string AccessoryType {get;set;}="Unknown";
    public static bool IsAccoutrement(SceneNode? node)=>node?.Type is "Accessory" or "Accoutrement" or "Hat";
    public static string[] Properties(SceneNode node)=>node.Type=="Accessory"?[..CommonProperties,"AccessoryType"]:CommonProperties;
    public static float[] Vector(float[] frame,string name)=>name switch
    {
        "AttachmentPos"=>frame[..3],
        "AttachmentRight"=>[frame[3],frame[6],frame[9]],
        "AttachmentUp"=>[frame[4],frame[7],frame[10]],
        "AttachmentForward"=>[-frame[5],-frame[8],-frame[11]],
        _=>[0,0,0]
    };
}

namespace BullerStudio.Models;

internal static class LocalMotorData
{
    internal static bool IsMotor(SceneNode node)=>node.Type is "Motor" or "Motor6D";
    internal static string? Property(SceneNode node,string name)=>!IsMotor(node)?null:name.ToLowerInvariant() switch
    {
        "currentangle"=>"CurrentAngle","desiredangle"=>"DesiredAngle","maxvelocity"=>"MaxVelocity",_=>null
    };
    internal static float Read(SceneNode node,string name)=>name switch
    {
        "CurrentAngle"=>node.MotorCurrentAngle,"DesiredAngle"=>node.MotorDesiredAngle,_=>node.MotorMaxVelocity
    };
    internal static bool Valid(string name,double value)=>double.IsFinite(value)&&Math.Abs(value)<=10000&&(name!="MaxVelocity"||value>=0);
    internal static void Store(SceneNode node,string name,float value)
    {
        switch(name)
        {
            case "CurrentAngle":node.MotorCurrentAngle=value;break;
            case "DesiredAngle":node.MotorDesiredAngle=value;break;
            case "MaxVelocity":node.MotorMaxVelocity=value;break;
        }
    }
    internal static void Normalize(SceneNode node)
    {
        foreach(var name in new[]{"CurrentAngle","DesiredAngle","MaxVelocity"})
        {
            var value=Read(node,name);
            if(!Valid(name,value))Store(node,name,0);
        }
    }
    internal static void Advance(SceneNode node,float deltaTime)
    {
        Normalize(node);
        var difference=node.MotorDesiredAngle-node.MotorCurrentAngle;
        var step=node.MotorMaxVelocity*deltaTime*60;
        node.MotorCurrentAngle=Math.Abs(difference)<=step?node.MotorDesiredAngle:node.MotorCurrentAngle+MathF.CopySign(step,difference);
    }
}

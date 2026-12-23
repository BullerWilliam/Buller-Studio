using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;
if(!LightingClock.TryFromMinutes(1470,out var time)||time!=.5f||LightingClock.Format(time)!="00:30:00")throw new Exception("next day");
if(!LightingClock.TryFromMinutes(-30,out time)||time!=23.5f||LightingClock.Format(time)!="23:30:00")throw new Exception("previous day");
if(!LightingClock.TryParse("21:30",out time)||time!=21.5f)throw new Exception("minutes");
if(!LightingClock.TryParse("1:02:03",out time)||LightingClock.Format(time)!="01:02:03")throw new Exception("seconds");
if(!LightingClock.TryParse("23:59:59",out time)||LightingClock.Format(time)!="23:59:59")throw new Exception("last second");
foreach(var bad in new[]{"","25:00","12:60","12:34:60","12:34:5x","12","1:2:3:4","-1:00"})
    if(LightingClock.TryParse(bad,out _))throw new Exception("invalid time "+bad);
if(LightingClock.TryFromMinutes(double.NaN,out _)||LightingClock.TryFromHours(double.PositiveInfinity,out _))throw new Exception("nonfinite");
if(!LightingClock.TryFromHours(24,out time)||time!=0||LightingClock.Format(24)!="00:00:00")throw new Exception("midnight");
if(!LightingClock.TryFromMinutes(double.MaxValue,out time)||time<0||time>=24)throw new Exception("huge time");
LightingClock.TryParse("09:10:11",out time);
var model=new SceneNode{Type="Lighting",ClockTime=time};
var copy=JsonSerializer.Deserialize<SceneNode>(JsonSerializer.Serialize(model))!;
if(LightingClock.Format(copy.ClockTime)!="09:10:11")throw new Exception("persisted");
Console.WriteLine("LIGHTING_CLOCK_MATH_OK");

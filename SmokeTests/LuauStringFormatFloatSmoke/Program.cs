using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source="""
assert(string.format('%e',1234.5)=='1.234500e+03' and string.format('%E',.00125)=='1.250000E-03','scientific exponent')
assert(string.format('%f',1.25)=='1.250000' and string.format('%.1f',1.25)=='1.2' and string.format('%.1f',1.75)=='1.8','fixed precision')
assert(string.format('%g',1234.5)=='1234.5' and string.format('%g',.000012345)=='1.2345e-05','general threshold')
assert(string.format('%.3g',999.9)=='1e+03' and string.format('%.3g',.000099999)=='0.0001','general rounded exponent')
assert(string.format('%#.4g',12)=='12.00' and string.format('%#.0f',2)=='2.' and string.format('%#.0e',2)=='2.e+00','alternate precision')
assert(string.format('%+09.2f',1.25)=='+00001.25' and string.format('%-8.2f',-1.25)=='-1.25   ','sign padding')
assert(string.format('%f',math.huge)=='inf' and string.format('%E',-math.huge)=='-INF','infinity spelling')
local nan=string.format('%g',0/0); assert(nan=='nan' or nan=='-nan','nan spelling')
assert(string.format('%.1f',-1/math.huge)=='-0.0' and string.format('%+g',0)=='+0','signed zero')
assert(string.format('%8f',math.huge)=='     inf' and string.format('%08f',math.huge)=='     inf','infinity padding')
assert(string.format('%.3g',1.234567890123e100)=='1.23e+100','large exponent')
assert(string.format('%f %* %d',1.25,true,12)=='1.250000 true 12','mixed')
assert(not pcall(string.format,'%100f',1) and not pcall(string.format,'%.100e',1) and not pcall(string.format,'%g',{}),'bounds')
assert(string.format('%.17g',1.0000000000000002)=='1.0000000000000002','reference %.17g 1.0000000000000002')
assert(string.format('%.17g',0.1)=='0.10000000000000001','reference %.17g 0.1')
assert(string.format('%.17g',1.7976931348623157e+308)=='1.7976931348623157e+308','reference %.17g 1.7976931348623157e+308')
assert(string.format('%.17g',5e-324)=='4.9406564584124654e-324','reference %.17g 5e-324')
assert(string.format('%e',5e-324)=='4.940656e-324','reference %e 5e-324')
assert(string.format('%#.6g',9.99996e-05)=='9.99996e-05','reference %#.6g 9.99996e-05')
assert(string.format('%#.6g',999999.6)=='1.00000e+06','standard six significant digits at exponent transition')
assert(string.format('%#.6g',0.0001)=='0.000100000','reference %#.6g 0.0001')
assert(string.format('%#.6g',1e-05)=='1.00000e-05','reference %#.6g 1e-05')
assert(string.format('%.30f',0.1)=='0.100000000000000005551115123126','reference %.30f 0.1')
assert(string.format('%.10e',-1.23456789012345e-200)=='-1.2345678901e-200','reference %.10e -1.23456789012345e-200')
assert(string.format('% 020.5E',1.234567890123e+100)==' 00000001.23457E+100','reference % 020.5E 1.234567890123e+100')
assert(string.format('%.99e',1.25)=='1.250000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000e+00','reference %.99e 1.25')
assert(string.format('%.4g',-0.012345)=='-0.01235','reference %.4g -0.012345')
assert(string.format('%.0g',9.9)=='1e+01','reference %.0g 9.9')
print('LUAU_STRING_FORMAT_FLOAT_OK')
""" };
scene.Scripts.Add(lua); var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.SequenceEqual(["LUAU_STRING_FORMAT_FLOAT_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LUAU_STRING_FORMAT_FLOAT_OK");

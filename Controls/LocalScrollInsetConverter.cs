using BullerStudio.Services;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace BullerStudio.Controls;

public sealed class LocalScrollInsetConverter:IMultiValueConverter
{
    public object Convert(object[] values,Type targetType,object parameter,CultureInfo culture)
    {
        if(values.Length<6)return new Thickness(0);
        var left=values[2] is string side&&side=="Left";
        var thickness=values[3] is int size?Math.Clamp(size,0,100):0;
        var vertical=values[4] is Visibility.Visible;var horizontal=values[5] is Visibility.Visible;
        var v=LocalScrollInset.Reserve(values[0] as string,vertical,thickness);
        var h=LocalScrollInset.Reserve(values[1] as string,horizontal,thickness);
        return (parameter as string) switch
        {
            "VerticalBar"=>new Thickness(0,0,0,horizontal?thickness:0),
            "HorizontalBar"=>new Thickness(left&&vertical?thickness:0,0,!left&&vertical?thickness:0,0),
            _=>new Thickness(left?v:0,0,left?0:v,h)
        };
    }
    public object[] ConvertBack(object value,Type[] targetTypes,object parameter,CultureInfo culture)=>throw new NotSupportedException();
}

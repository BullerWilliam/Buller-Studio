namespace BullerStudio.Models;

public sealed record LocalGuiImageFrame(int Width,int Height,byte[] Rgba)
{
    public bool Valid=>Width is >0 and <=512&&Height is >0 and <=512&&Rgba.Length==Width*Height*4;
    public byte[] ToBgra()
    {
        if(!Valid)throw new InvalidOperationException("Invalid local GUI image frame.");
        var pixels=(byte[])Rgba.Clone();
        for(int i=0;i<pixels.Length;i+=4)(pixels[i],pixels[i+2])=(pixels[i+2],pixels[i]);
        return pixels;
    }
}

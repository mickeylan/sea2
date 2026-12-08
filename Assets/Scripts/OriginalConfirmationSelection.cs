using System;
using System.IO;
namespace Sea2.Prototype
{
    // Original 23A71/GRAPH0 choice rectangle, palette-index XOR7, not RGB inversion.
    public static class OriginalConfirmationSelection
    {
        public static byte[] Apply(byte[] bottomUpRgba, byte[] palette, int selection)
        {
            if(bottomUpRgba==null||bottomUpRgba.Length!=144*56*4||palette==null||palette.Length!=48||selection<0||selection>1)throw new ArgumentException("Original choice bitmap/palette/selection");
            byte[] output=(byte[])bottomUpRgba.Clone();
            for(int y=22;y<42;y++)for(int x=20+64*selection;x<68+64*selection;x++)
            {
                int p=((55-y)*144+x)*4,index=-1;
                for(int i=0;i<16;i++)if(palette[i*3]==output[p]&&palette[i*3+1]==output[p+1]&&palette[i*3+2]==output[p+2])
                {if(index!=-1)throw new InvalidDataException("Ambiguous source palette");index=i;}
                if(index<0)throw new InvalidDataException("Choice pixel outside original palette");
                int target=(index^7)*3;for(int c=0;c<3;c++)output[p+c]=palette[target+c];
            }
            return output;
        }
    }
}

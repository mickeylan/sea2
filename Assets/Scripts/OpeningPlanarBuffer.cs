using System;

namespace Sea2.Prototype
{
    // OPEN 13da/5ce/2bfe buffer convention: four plane bytes per eight pixels.
    // This is a byte-layout adapter, not a guessed scene/resource association.
    public static class OpeningPlanarBuffer
    {
        public static byte[] Encode(byte[] indices,int width,int height)
        {
            if(indices==null || width<=0 || width>640 || (width&7)!=0 || height<=0 || height>480 || indices.Length!=width*height)
                throw new ArgumentException("Planar dimensions.");
            foreach(byte pixel in indices)if(pixel>15)throw new ArgumentException("Four-plane index.");
            byte[] result=new byte[indices.Length/2];
            for(int i=0;i<indices.Length;i++)
                for(int plane=0;plane<4;plane++)
                    if((indices[i]&(1<<plane))!=0)result[(i/8)*4+plane]|=(byte)(128>>(i&7));
            return result;
        }
        public static byte[] Decode(byte[] planes,int width,int height)
        {
            if(planes==null || width<=0 || width>640 || (width&7)!=0 || height<=0 || height>480 || planes.Length!=width*height/2)
                throw new ArgumentException("Planar dimensions.");
            byte[] result=new byte[width*height];
            for(int i=0;i<result.Length;i++)
                for(int plane=0;plane<4;plane++)
                    if((planes[(i/8)*4+plane]&(128>>(i&7)))!=0)result[i]|=(byte)(1<<plane);
            return result;
        }
    }
}

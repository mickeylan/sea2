using System;
using System.IO;
using System.Security.Cryptography;

namespace Sea2.Prototype
{
    // Authenticated static resources, NOT John's initialized city or a renderer.
    // Special map100 deliberately has no inferred tile-family mapping.
    public sealed class OriginalPortBank
    {
        public const string AssetSha256="fdc27d33af888f959e979bbbf4ed2c0e8bbfedd3eb6707e520dec259e6e3ef74";
        public const int MapCount=101,MapSize=96,FamilyCount=7;
        private readonly byte[] bytes;
        private const int Maps=8,Families=Maps+101*9216,Layouts=Families+100,Tiles=Layouts+2424;
        public OriginalPortBank(byte[] data)
        {
            if(data==null || data.Length!=Tiles+7*30724) throw new ArgumentException("Port bank length.");
            bytes=(byte[])data.Clone();
            using(var hash=SHA256.Create())
                if(BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant()!=AssetSha256)
                    throw new ArgumentException("Port bank identity.");
            if(System.Text.Encoding.ASCII.GetString(bytes,0,8)!="S2PORT01") throw new InvalidDataException("Port bank header.");
        }
        private static void Map(int map)
        { if(map<0 || map>=MapCount) throw new ArgumentOutOfRangeException("map"); }
        public byte Tile(int map,int x,int y)
        {
            Map(map);
            if(x<0 || y<0 || x>=96 || y>=96) throw new ArgumentOutOfRangeException("x/y");
            return bytes[Maps+map*9216+y*96+x];
        }
        public int? TileFamily(int map)
        { Map(map);return map==100?(int?)null:bytes[Families+map]; }
        private byte[] Copy(int offset,int count)
        { var result=new byte[count];Buffer.BlockCopy(bytes,offset,result,0,count);return result; }
        public byte[] CopyMap(int map) { Map(map);return Copy(Maps+map*9216,9216); }
        public byte[] CopyEntrances(int map) { Map(map);return Copy(Layouts+map*24,24); }
        // Raw payload only: pixel plane stride/palette is not yet authenticated.
        public byte[] CopyTilePayload(int family)
        {
            if(family<0 || family>=7) throw new ArgumentOutOfRangeException("family");
            return Copy(Tiles+family*30724,30720);
        }
        public byte[] CopyFamilyParameters(int family)
        {
            if(family<0 || family>=7) throw new ArgumentOutOfRangeException("family");
            return Copy(Tiles+family*30724+30720,4);
        }
    }
}

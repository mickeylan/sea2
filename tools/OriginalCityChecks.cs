using System;
using Sea2.Engine;
using Sea2.Prototype;

public static class OriginalCityChecks
{
    private static int checks;
    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException("FAIL OriginalCity: " + label);
        checks++;
    }
    private static void Throws(Action action, string label)
    {
        bool threw = false;
        try { action(); } catch (ArgumentException) { threw = true; }
        Check(threw, label);
    }
    private static byte[] Layout0()
    {
        return new byte[] { 41,59,54,34,79,64,54,67,36,46,48,7,38,35,69,49,31,59,14,47,12,62,255,255 };
    }
    public static int Run()
    {
        checks = 0;
        byte[] map = new byte[9216], layout = Layout0();
        OriginalCity city = new OriginalCity(map, layout, 29, 34, 40);
        map[96] = 239; layout[6] = 1;
        Check(city.Tile(0,1) == 0 && city.Entrance(3).X == 54, "defensive copies");
        Throws(delegate { new OriginalCity(null, Layout0(), 0,0,0); }, "null map");
        Throws(delegate { new OriginalCity(new byte[95*96], Layout0(), 0,0,0); }, "wrong map size");
        Throws(delegate { new OriginalCity(new byte[9216], null, 0,0,0); }, "null layout");
        Throws(delegate { new OriginalCity(new byte[9216], new byte[22], 0,0,0); }, "wrong layout size");
        Throws(delegate { new OriginalCity(new byte[9216], Layout0(), 3,2,4); }, "inverted thresholds");
        map[0] = 240;
        Throws(delegate { new OriginalCity(map, Layout0(), 0,0,0); }, "invalid tile index");
        Throws(delegate { city.Tile(96,0); }, "tile bounds");
        Throws(delegate { city.Entrance(12); }, "slot bounds");
        bool refusal;
        Check(!city.TryTerrainRefusal(95,0,out refusal), "right edge explicitly unsampled");
        Check(!city.TryTerrainRefusal(0,95,out refusal), "bottom edge explicitly unsampled");
        Check(!city.TryTerrainRefusal(-1,0,out refusal), "negative sample");
        Check(city.TryTerrainRefusal(94,94,out refusal) && !refusal, "last safe sample");
        byte[] nextRow = new byte[9216];
        nextRow[11*96+10] = 34;
        OriginalCity rowCity = new OriginalCity(nextRow,Layout0(),29,34,40);
        Check(rowCity.TryTerrainRefusal(10,10,out refusal) && refusal, "reads following row, not current row");
        Check(rowCity.TryTerrainRefusal(10,9,out refusal) && !refusal, "does not move footprint by two rows");
        nextRow[11*96+10] = 0; nextRow[11*96+11] = 29;
        rowCity = new OriginalCity(nextRow,Layout0(),29,34,40);
        Check(rowCity.TryTerrainRefusal(10,10,out refusal) && refusal, "right neighboring footprint cell");
        byte[,] parameters = { {29,34,40},{21,26,31},{20,25,30},{22,26,31},{37,42,48},{32,37,46},{21,22,27} };
        for (int family=0; family<7; family++)
        for (int a=0; a<256; a++)
        for (int b=0; b<256; b++)
        {
            byte l=parameters[family,0], m=parameters[family,1], h=parameters[family,2];
            bool firstCellAllows = a < m;
            bool secondCellAllows = b < l || (b >= m && b < h);
            Check(OriginalCity.TerrainRefuses((byte)a,(byte)b,l,m,h) == !(firstCellAllows && secondCellAllows), "seven-family byte-domain predicate");
        }
        for(int i=0; i<11; i++)
        {
            GridPosition entry = city.Entrance(i);
            Check(city.FindEntrance(entry.X,entry.Y)==i, "entrance exact matching/order");
        }
        Check(city.FindEntrance(54,68)==-1 && city.FindEntrance(255,255)==-1, "no approximate/sentinel entrance");
        OriginalCity zeroCity = new OriginalCity(new byte[9216],new byte[24],0,1,2);
        Check(zeroCity.FindEntrance(0,0)==0, "zero pair retained and first match wins");
        CityArrival arrival=city.ArrivalFromSea();
        Check(arrival.World.Equals(new GridPosition(54,68)), "slot3 below-entry landing");
        Check(arrival.Viewport.Equals(new GridPosition(42,54)) && arrival.Local.Equals(new GridPosition(12,14)), "arrival viewport and local coordinates");
        CityOccupant[] occupants = city.InitialOccupants();
        int[,] expected = { {39,60,2},{52,35,2},{79,64,2},{34,47,2},{43,60,0},{56,35,1},{255,255,2},{38,47,3} };
        for(int i=0;i<8;i++) Check(occupants[i].X==expected[i,0] && occupants[i].Y==expected[i,1] && occupants[i].Type==expected[i,2], "ordinary occupancy record");
        Check(occupants[0].Contains(38,59) && !occupants[0].Contains(37,59), "occupancy footprint +/-1");
        occupants[0]=new CityOccupant(0,0,0);
        Check(city.InitialOccupants()[0].X==39, "occupant array not shared");
        // All legal slot-3 coordinates with a representable below-entry landing.
        for(int x=0;x<96;x++) for(int y=0;y<95;y++)
        {
            byte[] testLayout=Layout0(); testLayout[6]=(byte)x; testLayout[7]=(byte)y;
            CityArrival landed=new OriginalCity(new byte[9216],testLayout,29,34,40).ArrivalFromSea();
            Check(landed.World.X==x && landed.World.Y==y+1 && landed.Viewport.X>=0 && landed.Viewport.X<=72
                && landed.Viewport.Y>=0 && landed.Viewport.Y<=72
                && landed.Local.X+landed.Viewport.X==x && landed.Local.Y+landed.Viewport.Y==y+1, "arrival algebra");
        }
        for(int axis=0;axis<2;axis++) for(int v=0;v<=72;v++) for(int p=0;p<=22;p++) for(int d=-1;d<=1;d+=2)
        {
            GridPosition local=axis==0 ? new GridPosition(p,12) : new GridPosition(12,p);
            GridPosition view=axis==0 ? new GridPosition(v,30) : new GridPosition(30,v);
            GridPosition nl,nv;
            bool accepted=OriginalCityViewport.TryStep(local,view,axis==0?d:0,axis==1?d:0,out nl,out nv);
            Check(accepted==(p+d>=0 && p+d<=22), "local candidate bounds");
            if(!accepted) { Check(nl.Equals(local) && nv.Equals(view), "rejected scroll unchanged"); continue; }
            int newP=axis==0?nl.X:nl.Y, newV=axis==0?nv.X:nv.Y;
            Check(newP+newV==p+v+d && newP>=0 && newP<=22 && newV>=0 && newV<=72, "scroll world-coordinate conservation");
            int expectedV=v;
            if(d<0 && p+d<4 && v>0) expectedV--;
            if(d>0 && p+d>18 && v<72) expectedV++;
            Check(newV==expectedV, "scroll threshold and offset cap");
        }
        GridPosition unusedLocal,unusedView;
        Check(!OriginalCityViewport.TryStep(new GridPosition(12,12),new GridPosition(0,0),1,1,out unusedLocal,out unusedView), "diagonal rejected");
        Check(!OriginalCityViewport.TryStep(new GridPosition(12,12),new GridPosition(0,0),int.MinValue,0,out unusedLocal,out unusedView), "overflow-safe invalid direction");
        return checks;
    }
    public static int CheckMap(byte[] map,int l,int m,int h,int expectedBlocked,int expectedClear)
    {
        OriginalCity city=new OriginalCity(map,Layout0(),(byte)l,(byte)m,(byte)h);
        int blocked=0,clear=0;
        for(int y=0;y<95;y++) for(int x=0;x<95;x++)
        {
            bool refusal;
            if(!city.TryTerrainRefusal(x,y,out refusal)) throw new InvalidOperationException("Source map sample rejected");
            if(refusal) blocked++; else clear++;
        }
        if(blocked!=expectedBlocked || clear!=expectedClear)
            throw new InvalidOperationException("Source map count mismatch: " + blocked + "/" + clear);
        return blocked+clear;
    }
}

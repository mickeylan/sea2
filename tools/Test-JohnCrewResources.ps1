$ErrorActionPreference='Stop'
python tools/Test-JohnCrewResources.py
if($LASTEXITCODE-ne0){throw "Crew offline resource test exit $LASTEXITCODE"}
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnCrewResources.cs')
$harness=@'
public static class CrewResourceCheck {
    static void Check(bool ok,string why){if(!ok)throw new System.Exception(why);}
    public static void Run(byte[] bank){
        var r=new Sea2.Prototype.JohnCrewResources(bank);
        byte[] name={0x93,0x71};int accepted=0,refused=0;
        for(int i=0;i<65536;i++){
            ushort a=(ushort)i,b=(ushort)(65535-i);
            string x=unchecked((short)a).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(4);
            string y=unchecked((short)b).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(4);
            bool fits=x.Length==4&&y.Length==4;
            try {
                byte[] row=r.TableRow(name,a,b);Check(fits,"unbounded signed field");
                Check(row.Length==26&&row[0]==0x93&&row[1]==0x71,"name/source byte width");
                for(int k=2;k<17;k++)Check(row[k]==32,"A1BB padding");
                Check(System.Text.Encoding.ASCII.GetString(row,17,9)==x+"/"+y,"A1BD signed words");
                row[0]=0;Check(name[0]==0x93,"name mutation");accepted++;
            }catch(System.NotSupportedException){Check(!fits,"valid source field refused");refused++;}
        }
        Check(accepted>0&&refused>0&&accepted+refused==65536,"complete word domain");
        foreach(int id in new[]{0x1d,0x1e,0x1f,0x20,0x21,0x79,0x7a,0x7b,0x22,0x7c,0x7d,0x23,0x359,0x35a}){
            byte[] raw=r.Message(id);byte first=raw[0];raw[0]^=255;Check(r.Message(id)[0]==first,"message clone");
        }
        byte[] title=r.TableTitle();Check(title.Length==19,"source title19");title[0]=0;Check(r.TableTitle()[0]==0xad,"title clone");
        byte[] g=r.Glyph(0x9371);byte original=g[0];g[0]^=255;Check(r.Glyph(0x9371)[0]==original,"PAT clone");
        byte[] bad=(byte[])bank.Clone();bad[0]=0;bool rejected=false;
        try{new Sea2.Prototype.JohnCrewResources(bad);}catch(System.IO.InvalidDataException){rejected=true;}Check(rejected,"identity gate");
        foreach(byte[] n in new[]{new byte[0],new byte[18],new byte[]{0x93},new byte[]{0}}){
            rejected=false;try{r.TableRow(n,1,1);}catch(System.NotSupportedException){rejected=true;}catch(System.IO.InvalidDataException){rejected=true;}Check(rejected,"name bounds");
        }
        System.Console.WriteLine("PASS crew runtime resource 65536 independent signed-word pairs accepted="+accepted+" refused-width="+refused+"/26-byte rows/17-byte name padding/clone-corrupt-name gates; NOT connected UI or Player");
    }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$harness)
[CrewResourceCheck]::Run([IO.File]::ReadAllBytes('Assets/StreamingAssets/OriginalCity/john-crew-resources.bytes'))

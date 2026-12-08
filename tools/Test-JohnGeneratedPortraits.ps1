$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnGeneratedPortraits.cs')
$source+=@'
namespace Sea2.Prototype {public static class GeneratedPortraitOracle {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}
 public static void Run(){
  byte[] bank=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-generated-portraits.bytes");var owner=new JohnGeneratedPortraits(bank);
  int[] sizes={792,1128,432,576,456},dest={0,792,504,696,1080},counts={8,8,8,4,8},shift={0,3,8,6,11};long pixels=0;int routes=0;
  for(int style=0;style<7;style++)for(int component=0;component<5;component++)for(int index=0;index<counts[component];index++){
   ushort face=(ushort)(0xc000|(index<<shift[component]));int[] selected={face&7,(face>>3)&7,(face>>8)&7,(face>>6)&3,(face>>11)&7};byte[] planes=new byte[1920];
   for(int c=0;c<5;c++){
    byte[] raw=File.ReadAllBytes("Builds/PortEntryEvidence/GeneratedPortraitComponents/s"+style+"-c"+c+"-i"+selected[c]+".bin");C(raw.Length==sizes[c],"rawsize");
    for(int i=0;i<raw.Length;i++)planes[dest[c]+i]=(byte)(c<2?raw[i]:planes[dest[c]+i]|raw[i]);
   }
   byte[] expected=new byte[5120];for(int cell=0;cell<640;cell++)for(int p=0;p<3;p++)for(int bit=0;bit<8;bit++)if((planes[cell*3+p]&(128>>bit))!=0)expected[cell*8+bit]|=(byte)(1<<p);
   byte[] actual=owner.Portrait(face,style);C(actual.Length==5120,"size");for(int i=0;i<5120;i++){C(actual[i]==expected[i],"independent rawcomposition pixel"+i);pixels++;}
   actual[0]=255;C(owner.Portrait(face,style)[0]==expected[0],"outputclone");routes++;
  }
  bank[10]^=1;C(owner.Portrait(0,0).Length==5120,"inputclone");
  foreach(int style in new[]{-1,7,255}){bool bad=false;try{owner.Portrait(0,style);}catch(NotSupportedException){bad=true;}C(bad,"unknown style refusal");}
  foreach(int at in new[]{0,8,10,175149}){byte[] corrupt=File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-generated-portraits.bytes");corrupt[at]^=1;bool bad=false;try{new JohnGeneratedPortraits(corrupt);}catch(InvalidDataException){bad=true;}C(bad,"corruption refusal");}
  Console.WriteLine("PASS generatedportrait "+routes+" source-selector/style routes/"+pixels+" independentlyrawdecoded pixels/"+checks+" assertions/clones/4corruptions/3unknownstyles/no RNG; NOT connecteddrink business");
 }
}}
'@
Add-Type -TypeDefinition $source
[Sea2.Prototype.GeneratedPortraitOracle]::Run()

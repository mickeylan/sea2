$ErrorActionPreference='Stop'
& python tools/Export-OriginalPorts.py
if($LASTEXITCODE -ne 0){throw 'Static port export failed'}
$harness=@'
public static class PortBankChecks
{
 static int checks;
 static void Check(bool value){checks++;if(!value)throw new System.Exception("Port bank assertion "+checks);}
 static void Reject(System.Action action){bool rejected=false;try{action();}catch(System.ArgumentException){rejected=true;}Check(rejected);}
 public static int Run(byte[] bytes)
 {
  var bank=new Sea2.Prototype.OriginalPortBank(bytes);
  for(int map=0;map<101;map++)
  {
   byte[] copy=bank.CopyMap(map);Check(copy.Length==9216);
   for(int y=0;y<96;y++)for(int x=0;x<96;x++)
   {int i=y*96+x;Check(bank.Tile(map,x,y)==bytes[8+map*9216+i] && copy[i]==bank.Tile(map,x,y) && copy[i]<240);}
   byte[] entries=bank.CopyEntrances(map);Check(entries.Length==24);
   for(int i=0;i<24;i++)Check(entries[i]==bytes[8+101*9216+100+24*map+i]);
   copy[0]^=255;Check(copy[0]!=bank.Tile(map,0,0));
   if(map<100)Check(bank.TileFamily(map)==bytes[8+101*9216+map] && bank.TileFamily(map)<7);
   else Check(bank.TileFamily(map)==null);
  }
  int at=8+101*9216+100+2424;
  for(int family=0;family<7;family++)
  {
   byte[] tiles=bank.CopyTilePayload(family),parameters=bank.CopyFamilyParameters(family);
   Check(tiles.Length==30720 && parameters.Length==4);
   for(int i=0;i<tiles.Length;i++)Check(tiles[i]==bytes[at+30724*family+i]);
   for(int i=0;i<4;i++)Check(parameters[i]==bytes[at+30724*family+30720+i]);
   tiles[0]^=255;Check(tiles[0]!=bank.CopyTilePayload(family)[0]);
  }
  byte original=bank.Tile(0,0,0);bytes[8]^=255;Check(bank.Tile(0,0,0)==original);
  Reject(()=>new Sea2.Prototype.OriginalPortBank(bytes));
  Reject(()=>new Sea2.Prototype.OriginalPortBank(null));
  Reject(()=>new Sea2.Prototype.OriginalPortBank(new byte[1]));
  Reject(()=>bank.CopyMap(-1));Reject(()=>bank.CopyMap(101));
  Reject(()=>bank.Tile(0,-1,0));Reject(()=>bank.Tile(0,0,96));
  Reject(()=>bank.CopyTilePayload(7));Reject(()=>bank.CopyFamilyParameters(-1));
  return checks;
 }
}
'@
Add-Type -TypeDefinition ((Get-Content -Raw Assets/Scripts/OriginalPortBank.cs)+$harness)
$count=[PortBankChecks]::Run([IO.File]::ReadAllBytes('Builds/OriginalPortEvidence/ports.bytes'))
Write-Output "PASS OriginalPortBank: $count assertions; 101 real maps/7 tile payloads/entrances/immutability/identity/bounds; NOT identified John start or rendered UI"

$ErrorActionPreference='Stop'
$check=@'
public static class MoneyDisplayCheck {
 public static int Run() {
  uint[] values={0,1000,10000,600000000,655360000,0xffffffff,0x80000000,0x7fffffff};
  string[] upper={"    0"," 1000","    0","    0","    0","   -1","-3648"," 3647"},lower={"    0","    0","    1","60000","    0","    0","47396","18140"};
  for(int i=0;i<values.Length;i++){string[] rows=JohnMoneyDisplay.Rows(values[i]);if(rows[0]!=upper[i] || rows[1]!=lower[i])throw new Exception("Source signed DWORD / low AX format at "+values[i]);}
  // Independent sign/magnitude oracle: no signed C# division or remainder.
  for(ulong raw=0;raw<=0xffffffffUL;raw+=65537UL){
   long value=raw<0x80000000UL?(long)raw:(long)raw-4294967296L;
   long magnitude=value<0?-value:value, q=magnitude/10000L, r=magnitude-q*10000L;
   if(value<0){q=-q;r=-r;}
   string a=r.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(5,' '),b=((q+262144L)%65536L).ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(5,' ');
   string[] actual=JohnMoneyDisplay.Rows((uint)raw);if(actual[0]!=a||actual[1]!=b)throw new Exception("Independent signed/AX sweep "+raw);
  }
  var c=new byte[307200];for(int i=0;i<c.Length;i++)c[i]=13;
  // Synthetic bit-pattern oracle tests placement only, NOT original BIOS font fidelity.
  JohnMoneyDisplay.Draw(c,1000,delegate(byte code){var g=new byte[8];for(int i=0;i<8;i++)g[i]=(byte)(code^i);return g;});
  for(int y=0;y<480;y++)for(int x=0;x<640;x++){
   int row=(y>=360&&y<376)?0:(y>=400&&y<416)?1:-1;byte expected=13;
   if(row>=0&&x>=40&&x<80){int column=(x-40)/8,bit=(x-40)%8,sourceY=(y-(row==0?360:400))/2;string text=row==0?" 1000":"    0";expected=(byte)(((((byte)text[column]^sourceY)>>(7-bit))&1)!=0?0:7);}
   if(c[y*640+x]!=expected)throw new Exception("Pixel outside two opaque bands / repeated ROM row mismatch");
  }
  bool rejected=false;try{JohnMoneyDisplay.Draw(c,1000,null);}catch(ArgumentNullException){rejected=true;}if(!rejected)throw new Exception("Missing font silently substituted");
  for(int i=0;i<c.Length;i++)c[i]=13;
  rejected=false;try{JohnMoneyDisplay.Draw(c,1000,delegate(byte code){return new byte[7];});}catch(ArgumentException){rejected=true;}if(!rejected)throw new Exception("Bad ROM size accepted");
  for(int i=0;i<c.Length;i++)if(c[i]!=13)throw new Exception("Invalid evidence partially painted");
  return 307200;
 }
}
'@
Add-Type -TypeDefinition ("using Sea2.Prototype;`n"+[IO.File]::ReadAllText('Assets/Scripts/JohnMoneyDisplay.cs')+"`n"+$check)
$count=[MoneyDisplayCheck]::Run()
Write-Output "PASS money8rawDWORDcases+65536signMagnitude/lowAXcases/$count independent pixels/two40x16bands/24rowgap untouched/ROMrows duplicated/missing font refused; synthetic glyph fixture NOT original BIOS evidence"

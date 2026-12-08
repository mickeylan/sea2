$ErrorActionPreference='Stop'
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnAppointmentResultResources.cs')
$source+=@'
public static class ResultResourceOracle {
 public static void Run(){
  byte[] a=System.IO.File.ReadAllBytes("Builds/PortEntryEvidence/AppointmentResult/result.bytes"),b=System.IO.File.ReadAllBytes("Builds/PortEntryEvidence/AppointmentResultNames/names.bytes");
  var r=new Sea2.Prototype.JohnAppointmentResultResources(a,b);
  if(r.Start(0)!=1||r.End(0)!=5||r.Start(1)!=5||r.End(1)!=7||r.End(2)!=10)throw new System.Exception("source ranges");
  byte[] g=r.Glyph(0xa076);g[0]^=1;if(g[0]==r.Glyph(0xa076)[0])throw new System.Exception("glyph clone");
  if(r.Format(0x21b,new byte[]{65}).Length!=3||r.Format(0x22c,4)[2]!=52)throw new System.Exception("source format");
  bool no=false;a[8]^=1;try{new Sea2.Prototype.JohnAppointmentResultResources(a,b);}catch(System.IO.InvalidDataException){no=true;}if(!no)throw new System.Exception("corruption accepted");
  System.Console.WriteLine("PASS result resources C# compile/three source ranges1..5,5..7,7..10/PAT clones/two conversions/corruption refusal; NOT resultUI or actual elapsed days");
 }
}
'@
Add-Type -TypeDefinition $source
[ResultResourceOracle]::Run()

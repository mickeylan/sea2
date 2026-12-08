$ErrorActionPreference='Stop'
$prefix=([IO.File]::ReadAllText('tools/Test-JohnServiceVisit.ps1') -split '\$source\+=@',2)[0]
Invoke-Expression $prefix
$source+=@'
public static class ServicePoorConnectedOracle {
 static long checks;static void C(bool b,string m){checks++;if(!b)throw new Exception(m);}static byte[] Load(string n){return File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/"+n);}
 public static void Run(){int routes=0;foreach(bool animated in new[]{false,true})foreach(int actor in new[]{69,120,255}){
 byte[] ds=new byte[65536],template=File.ReadAllBytes("Builds/PortEntryEvidence/init-DS-template.bin");Array.Copy(template,0,ds,0xca4,template.Length);ds[0xaeee]=0xf1;ds[0xaeef]=0x2b;ds[0xc2ce]=0xb6;ds[0xc2cf]=0x12;ds[0xca4]=(byte)(animated?1:0);for(int i=0;i<30;i++)ds[0x2e1b+i]=255;
 if(actor!=255){ds[0x2e1b]=(byte)actor;int p=0x12b6+50*actor;ds[p+26]=31;ds[p+27]=0;ds[p+46]=4;}ds[0x12ae]=9;ds[0x12af]=ds[0x12b0]=ds[0x12b1]=0;
 // These domains are irrelevant to the source poor branch: do not preflight
 // normal payment callbacks or reclassify their flags as eligibility.
 ds[0xd5e]=ds[0xd5f]=1;
 byte[] original=(byte[])ds.Clone(),c=new byte[307200];var bounds=new List<int>();var clock=new JohnDriverIrqClock();var v=new JohnServiceVisit(ds,c,Load,File.ReadAllBytes("Assets/StreamingAssets/Facility1Resources/facility1-resources.bytes"),b=>new byte[8],clock,b=>{bounds.Add(b);return 0;});
 C(v.Stage==JohnServiceVisit.Phase.Wait&&v.MessageId==0x92&&bounds.Count==0&&v.RefusalOwner.MessageId==0,"92 ACK before refusal portrait RNG");v.Poll(c,0);C(v.Poll(c,1000000),"source24IRQ hides initial indicator before snapshot");byte[] upper=(byte[])c.Clone();C(!v.Key(c,32)&&v.Key(c,13)&&v.MessageId==0x93&&v.RefusalOwner.Speaker==actor,"strict entry ACK then real9076/93");C(bounds.Count==(actor>=120?2:0),"only opening high fallback RNG");C(v.Key(c,27)&&v.Busy&&!v.Key(c,13),"93ACK then exclusive restore");int guard=0;long now=1000000;while(v.Stage!=JohnServiceVisit.Phase.Finished){C(guard++<200&&!v.Key(c,13),"no restore input");now+=20000;v.Poll(c,now);}C(v.RefusalOwner.RestoreWaits==(animated?10:0)&&!clock.Busy,"one796D lower10 then finished no MENU0E");for(int i=0;i<c.Length;i++)C(c[i]==upper[i],"restores entry92 canvas");byte[] after=v.State();for(int i=0;i<65536;i++)C(after[i]==original[i]&&ds[i]==original[i],"no charge/scratch/eligibility writes");C(v.Selection==-1&&!v.Poll(c,now),"finished no replay or phantom menu");routes++;
 }
 Console.WriteLine("PASS service poor"+routes+" composed synthetic routes/92ACK-before9076-93ACK/fixed69-high120-emptyFF/sourcecash9-not-forced-in-production/irrelevant-storyflags-no-block/one796D10/no-charge-full65536DS/fullcanvas/"+checks+" assertions; NOT actual natural Player");}
}
'@
Add-Type -TypeDefinition $source
[ServicePoorConnectedOracle]::Run()

$ErrorActionPreference='Stop'
# C# using clauses must precede both concatenated namespaces (PS5 in-memory).
$table=[IO.File]::ReadAllText('Assets/Scripts/JohnCrewTableScreen.cs') -replace '(?m)^using [^;]+;\r?\n',''
$source=[IO.File]::ReadAllText('Assets/Scripts/JohnCrewResources.cs')+"`n"+$table
$test=@'
public static class CrewTableCheck {
 static void C(bool b,string e){if(!b)throw new System.Exception(e);}
 static byte[] Ascii(byte a){byte[] g=new byte[8];for(int y=0;y<8;y++)g[y]=(byte)(a+31*y);return g;}
 static void Tile(byte[] c,byte[] bank,int offset,int x,int y,int width,int height){
   for(int yy=0;yy<height;yy++)for(int byteX=0;byteX<width;byteX++)for(int bit=0;bit<8;bit++){
     int at=offset+4*(yy*width+byteX),col=0;
     for(int plane=0;plane<4;plane++)if((bank[at+plane]&(128>>bit))!=0)col|=1<<plane;
     c[(y+yy)*640+x+8*byteX+bit]=(byte)col;
   }
 }
 static void Label(byte[] c,Sea2.Prototype.JohnCrewResources r,byte[] raw,int x,int y){
   for(int i=0;i<raw.Length;i++){
     byte a=raw[i];if(a==32){x+=8;continue;}
     bool wide=a>=0x81;byte[] g=wide?r.Glyph(a*256+raw[++i]):Ascii(a);int w=wide?16:8,h=wide?14:16;
     for(int yy=0;yy<h;yy++)for(int xx=0;xx<w;xx++){
       int at=wide?2*yy+xx/8:yy/2;c[(y+yy)*640+x+xx]=(byte)((g[at]&(128>>(xx%8)))==0?7:0);
     }x+=w;
   }
 }
 static void Xor(byte[] c,int row){for(int y=184+16*row;y<200+16*row;y++)for(int x=408;x<616;x++)c[y*640+x]^=7;}
 static byte[] Expected(byte[] before,byte[] ui,Sea2.Prototype.JohnCrewResources r,int n){
   byte[] c=(byte[])before.Clone();for(int y=152;y<352;y++)for(int x=400;x<640;x++)c[y*640+x]=7;
   // Independent physical-coordinate source primitive placements (TABLE x50,y112).
   Tile(c,ui,0x39a0,400,152,1,8);Tile(c,ui,0x39e0,632,152,1,8);
   for(int x=408;x<632;x+=8)Tile(c,ui,0x39c0,x,152,1,8);
   for(int y=160;y<344;y+=8)Tile(c,ui,0x3a00,400,y,1,8);Tile(c,ui,0x3a20,632,160,1,8);
   Tile(c,ui,0x3a40,400,168,1,8);Tile(c,ui,0x3a80,632,168,1,8);
   for(int x=408;x<632;x+=8)Tile(c,ui,0x3a60,x,168,1,8);
   Tile(c,ui,0x3aa0,400,176,1,8);Tile(c,ui,0x3ae0,616,176,1,8);
   for(int x=408;x<616;x+=8)Tile(c,ui,0x3ac0,x,176,1,8);
   for(int y=184;y<344;y+=8)Tile(c,ui,0x3b00,616,y,1,8);
   Tile(c,ui,0x3b20,400,344,1,8);Tile(c,ui,0x3b40,616,344,1,8);
   for(int x=408;x<616;x+=8)Tile(c,ui,0x3a60,x,344,1,8);
   for(int y=192;y<336;y+=8){Tile(c,ui,0x3b60,624,y,1,8);Tile(c,ui,0x3b80,632,y,1,8);}
   Tile(c,ui,0x3ba0,624,176,2,16);Tile(c,ui,0x3c20,624,336,2,16);
   for(int y=193;y<=334;y++)for(int x=629;x<=634;x++)c[y*640+x]=7;
   // 501F width26+4;5057 subtract2 => working28;54DA (28-19+2)/2+50=55.
   Label(c,r,r.TableTitle(),440,156);
   // Independent original bytes: name9371 +15spaces + %4d/%4d.
   for(int i=0;i<n;i++){
     var row=new System.Collections.Generic.List<byte>(new byte[]{0x93,0x71});
     for(int k=0;k<15;k++)row.Add(32);
     row.AddRange(System.Text.Encoding.ASCII.GetBytes(i.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(4)+"/ 100"));
     Label(c,r,row.ToArray(),408,184+16*i);
   }Xor(c,0);return c;
 }
 public static void Run(byte[] ui,byte[] bank){
   var r=new Sea2.Prototype.JohnCrewResources(bank);long pixels=0;int routes=0;
   byte[] original=new byte[307200];for(int i=0;i<original.Length;i++)original[i]=(byte)((i*7)&15);
   for(int n=1;n<=10;n++){
     byte[][] names=new byte[n][];ushort[] crew=new ushort[n],caps=new ushort[n];
     for(int i=0;i<n;i++){names[i]=new byte[]{0x93,0x71};crew[i]=(ushort)i;caps[i]=100;}
     var s=new Sea2.Prototype.JohnCrewTableScreen(ui,r);byte[] c=(byte[])original.Clone();
     s.Open(c,names,crew,caps,0,0,null,Ascii);byte[] expected=Expected(original,ui,r,n);
     for(int i=0;i<c.Length;i++){C(c[i]==expected[i],"full source raster n="+n+" pixel="+i);pixels++;}
     int row=-1;for(int i=1;i<n;i++){C(s.Key(c,31,out row)&&row==-1&&s.Selection==i,"Down source row");Xor(expected,i-1);Xor(expected,i);}
     C(s.Key(c,13,out row)&&row==n-1&&s.IsOpen,"index result before796D");
     // 5B9C calls33D8 BEFORE the enclosing796D: source removes selection now.
     Xor(expected,n-1);
     C(!s.Key(c,31,out row)&&!s.Key(c,13,out row),"closing input remains blocked");
     for(int i=0;i<c.Length;i++){C(c[i]==expected[i],"unhighlight before796D");pixels++;}
     byte[] target=s.RestoredTarget(c);for(int i=0;i<c.Length;i++){C(target[i]==original[i],"restore target");pixels++;}
     // Saved snapshot restores ONLY rectangle: unrelated drawing after Open survives.
     c[1]^=15;target=s.RestoredTarget(c);C(target[1]==c[1],"outside overwritten by snapshot");
     s.CompleteRestore();C(!s.IsOpen,"snapshot ownership");routes++;
     s.Open(c,names,crew,caps,0,0,null,Ascii);byte[] beforeEsc=(byte[])c.Clone();Xor(beforeEsc,0);
     C(s.Key(c,27,out row)&&row==65535&&s.IsOpen,"Esc result retains restore owner");
     C(!s.Key(c,13,out row),"Esc closing submission guard");
     for(int i=0;i<c.Length;i++){C(c[i]==beforeEsc[i],"Esc unhighlight before796D");pixels++;}s.CompleteRestore();
   }
   foreach(int mode in new[]{1,16}){
     var s=new Sea2.Prototype.JohnCrewTableScreen(ui,r);byte[] c=(byte[])original.Clone();bool rejected=false;
     try{s.Open(c,new byte[][]{new byte[]{0x93,0x71}},new ushort[]{1},new ushort[]{100},mode==1?1:0,mode==16?16:0,null,Ascii);}catch(System.NotSupportedException){rejected=true;}
     C(rejected&&!s.IsOpen,"unsupported mode acquired snapshot");for(int i=0;i<c.Length;i++){C(c[i]==original[i],"mode fault VRAM");pixels++;}
   }
   {var s=new Sea2.Prototype.JohnCrewTableScreen(ui,r);byte[] c=(byte[])original.Clone();bool rejected=false;
    try{s.Open(c,new byte[][]{new byte[]{0xff,0xff}},new ushort[]{1},new ushort[]{100},0,0,null,Ascii);}catch(System.NotSupportedException){rejected=true;}
    C(rejected&&!s.IsOpen,"unknown name acquired snapshot");for(int i=0;i<c.Length;i++){C(c[i]==original[i],"unknown glyph partial publish");pixels++;}}
   foreach(byte control in new byte[]{1,27,31,127,128}){
     var s=new Sea2.Prototype.JohnCrewTableScreen(ui,r);byte[] c=(byte[])original.Clone();bool rejected=false;
     try{s.Open(c,new byte[][]{new byte[]{control}},new ushort[]{1},new ushort[]{100},0,0,null,Ascii);}catch(System.NotSupportedException){rejected=true;}
     C(rejected&&!s.IsOpen,"name control acquired snapshot");for(int i=0;i<c.Length;i++){C(c[i]==original[i],"name control partial publish");pixels++;}
   }
   for(int lead=0xd9;lead<=255;lead++){
     var s=new Sea2.Prototype.JohnCrewTableScreen(ui,r);byte[] c=(byte[])original.Clone();bool rejected=false;int providerCalls=0;
     try{s.Open(c,new byte[][]{new byte[]{(byte)lead,65}},new ushort[]{1},new ushort[]{100},0,0,delegate(int code){providerCalls++;return new byte[28];},Ascii);}catch(System.NotSupportedException){rejected=true;}
     C(rejected&&!s.IsOpen&&providerCalls==0,"D9-FF must not be a wide PAT lead");
     for(int i=0;i<c.Length;i++){C(c[i]==original[i],"invalid lead partial publish");pixels++;}
   }
   System.Console.WriteLine("PASS crew TABLE7 "+routes+" roster sizes/"+pixels+" independent pixels/sourceframe-title19-name17-crew-cap26/selection-row-not-slot/deferredsnapshot/atomic-mode-glyph-refusal; synthetic ASCII, NOT host-connected Player");
 }
}
'@
Add-Type -TypeDefinition ($source+"`n"+$test)
$r='Assets/StreamingAssets/OriginalCity/'
[CrewTableCheck]::Run([IO.File]::ReadAllBytes($r+'john-dialogue-ui.bytes'),[IO.File]::ReadAllBytes($r+'john-crew-resources.bytes'))

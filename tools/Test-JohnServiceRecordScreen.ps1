$ErrorActionPreference='Stop'
$source='using System;using System.IO;using System.Collections.Generic;using System.Security.Cryptography;using Sea2.Prototype;'
foreach($n in @('JohnPostedQuoteCursor','JohnServiceRecordScreen','JohnServicePresentationResources')){$source+=[regex]::Replace([IO.File]::ReadAllText("Assets/Scripts/$n.cs"),'using System[^;]*;\s*','')+"`n"}
$source+=@'
public static class ServiceRecordOracle
{
    static int checks;
    static void Check(bool b,string why){checks++;if(!b)throw new Exception(why);}
    public static void Run()
    {
        var r=new JohnServicePresentationResources(File.ReadAllBytes("Builds/PortEntryEvidence/ServicePresentation/message138.bytes"),File.ReadAllBytes("Builds/PortEntryEvidence/ServiceHeader/header8b6a.bin"));
        byte[] header=r.Header(new byte[]{0xa3,0xfa,0,0x25});
        Check(BitConverter.ToString(header)=="81-62-A3-FA-81-63-0A","C string source substitution");
        header[0]=0;Check(r.Header(new byte[0])[0]==0x81,"header immutable");
        byte[] msg=r.EmptyServiceGiftMessage();byte expected=msg[0];msg[0]^=1;Check(r.EmptyServiceGiftMessage()[0]==expected,"message immutable");
        byte[] glyph=r.Glyph(0x8131);glyph[0]^=1;Check(r.Glyph(0x8131)[0]!=glyph[0],"PAT immutable");
        bool refused=false;try{r.Glyph(0xffff);}catch(NotSupportedException){refused=true;}Check(refused,"unknown glyph refusal");
        var s=new JohnServiceRecordScreen(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes"),delegate(int code){return new byte[28];},delegate(byte code){return new byte[8];});
        byte[] c=new byte[307200],face=new byte[5120];for(int i=0;i<c.Length;i++)c[i]=(byte)(i%13);for(int i=0;i<face.Length;i++)face[i]=(byte)(i%16);
        byte[] original=(byte[])c.Clone();
        s.Open(c,face,r.Header(new byte[]{0xa3,0xfa}),24);Check(s.IsOpen,"owned");
        for(int y=0;y<480;y++)for(int x=0;x<640;x++){
            if(x<160||x>=472||y<232||y>=376)Check(c[y*640+x]==original[y*640+x],"7EAC outside rectangle");
            if(x>=176&&x<240&&y>=248&&y<328)Check(c[y*640+x]==face[(y-248)*64+x-176],"source portrait position");
        }
        byte[] before=(byte[])c.Clone();s.Message(c,r.EmptyServiceGiftMessage());
        for(int y=0;y<480;y++)for(int x=0;x<640;x++)if(x<248||x>=464||y<272||y>=360)Check(c[y*640+x]==before[y*640+x],"7FFC preserves header/portrait/outside");
        byte[] restored=s.RestoredTarget(c);for(int i=0;i<c.Length;i++)Check(restored[i]==original[i],"exact retained restore");
        Check(s.IsOpen,"restore target not release");s.CompleteRestore();Check(!s.IsOpen,"release");
        byte[] refusedBefore=(byte[])c.Clone();
        refused=false;try{s.Open(c,face,r.Header(new byte[0]),16);}catch(NotSupportedException){refused=true;}Check(refused&&!s.IsOpen,"pitch refusal before publication");
        for(int i=0;i<c.Length;i++)Check(c[i]==refusedBefore[i],"pitch refusal canvas atomicity");
        var pats=new Dictionary<int,byte[]>();byte[] actualFace=null;
        using(var b=new BinaryReader(File.OpenRead("Assets/StreamingAssets/OriginalCity/john-facility-entrances.bytes"))){
            Check(System.Text.Encoding.ASCII.GetString(b.ReadBytes(8))=="S2JFENT1","entrance bank");
            int n=b.ReadUInt16();for(int i=0;i<n;i++){b.ReadUInt16();b.ReadBytes(15232);}n=b.ReadUInt16();for(int i=0;i<n;i++){b.ReadUInt16();b.ReadBytes(b.ReadUInt16());}
            n=b.ReadUInt16();for(int i=0;i<n;i++)pats.Add(b.ReadUInt16(),b.ReadBytes(28));
            n=b.ReadUInt16();for(int i=0;i<n;i++){int id=b.ReadUInt16();byte[] pixels=b.ReadBytes(5120);if(id==98)actualFace=pixels;}
            Check(b.BaseStream.Position==b.BaseStream.Length,"entrance bounds");
        }
        Check(actualFace!=null,"authentic portrait98 available");
        s=new JohnServiceRecordScreen(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes"),delegate(int code){byte[] g;return pats.TryGetValue(code,out g)?g:r.Glyph(code);},delegate(byte code){throw new Exception("Unexpected ASCII in measured route");});
        c=(byte[])original.Clone();header=r.Header(new byte[]{0xa3,0xfa,0xa0,0xdd,0x96,0x8a});s.Open(c,actualFace,header,24);
        for(int y=0;y<80;y++)for(int x=0;x<64;x++)Check(c[(248+y)*640+176+x]==actualFace[64*y+x],"actual98 pixels");
        foreach(int top in new[]{248,272}){
            byte[] text=top==248?header:r.EmptyServiceGiftMessage();if(top==272)s.Message(c,text);
            int col=31,row=top;
            for(int i=0;i<text.Length;i++){
                if(text[i]==10){if(col!=31){col=31;row+=24;}continue;}
                int code=256*text[i]+text[++i];byte[] g;pats.TryGetValue(code,out g);if(g==null)g=r.Glyph(code);
                for(int y=0;y<14;y++)for(int x=0;x<16;x++)Check(c[(row+y)*640+8*col+x]==(((g[2*y+x/8]>>(7-x%8))&1)!=0?0:7),"independent actual PAT raster");
                col+=2;if(col>56){col=31;row+=24;}
            }
        }
        restored=s.RestoredTarget(c);for(int i=0;i<c.Length;i++)Check(restored[i]==original[i],"actual route snapshot restore");s.CompleteRestore();
        Console.WriteLine("PASS service record raster/portrait/header/body exclusion/restore/ownership/resource clones assertions="+checks+"; authentic98/name/MSG138 PAT raster included, not Player acceptance");
        s=new JohnServiceRecordScreen(File.ReadAllBytes("Assets/StreamingAssets/OriginalCity/john-dialogue-ui.bytes"),delegate(int code){var g=new byte[28];for(int i=0;i<28;i++)g[i]=0xa5;return g;},delegate(byte code){var g=new byte[8];for(int i=0;i<8;i++)g[i]=0x5a;return g;});c=(byte[])original.Clone();s.Open(c,face,new byte[0],24);
        var lead=new byte[25];for(int i=0;i<lead.Length;i++)lead[i]=65;s.Message(c,lead);Check(s.Cursor.XByte==56&&s.Cursor.Y==232,"right equality doesnot wrap");before=(byte[])c.Clone();var oldCursor=s.Cursor;
        s.PreflightMessages(c,new[]{lead,new byte[]{0x81,0x31,66}},new[]{false,true});Check(object.ReferenceEquals(oldCursor,s.Cursor)&&s.IsOpen,"successful sequencepreflight doesnot publishcursor or ownership");for(int i=0;i<c.Length;i++)Check(c[i]==before[i],"successful sequencepreflight canvasimmutable");
        var over=new byte[]{65,1}; /* Unsupported control, not a source-disproved body-height gate. */ refused=false;try{s.PreflightMessages(c,new[]{lead,over},new[]{false,true});}catch(NotSupportedException){refused=true;}Check(refused&&object.ReferenceEquals(oldCursor,s.Cursor)&&s.IsOpen,"failedsequence cursor-snapshotatomic/unsupported-control atomic refusal");for(int i=0;i<c.Length;i++)Check(c[i]==before[i],"failedsequence canvasimmutable");
        s.Append(c,new byte[]{0x81,0x31,66});byte[] expectedCanvas=(byte[])before.Clone();for(int y=0;y<14;y++)for(int x=0;x<16;x++)expectedCanvas[(272+y)*640+448+x]=(byte)((0xa5&(128>>(x%8)))==0?7:0);for(int y=0;y<16;y++)for(int x=0;x<8;x++)expectedCanvas[(296+y)*640+248+x]=(byte)((0x5a&(128>>x))==0?7:0);for(int i=0;i<c.Length;i++)Check(c[i]==expectedCanvas[i],"appendwide-at56 plusnextline preservesentire307200/noimplicitclear");Check(s.Cursor.XByte==32&&s.Cursor.Y==256,"append endpoint inherited sourcewrap");
        before=(byte[])c.Clone();oldCursor=s.Cursor;refused=false;try{s.Append(c,over);}catch(NotSupportedException){refused=true;}Check(refused&&object.ReferenceEquals(oldCursor,s.Cursor),"append unsupportedcontrol cursoratomic");for(int i=0;i<c.Length;i++)Check(c[i]==before[i],"appendoverflow canvasatomic");
        s.Message(c,new byte[0]);expectedCanvas=(byte[])c.Clone();int col22=31,row22=232;foreach(byte ordinal in new byte[]{49,50}){var literal=new byte[]{0x9e,0xc8,ordinal,0xad,0xaf,0xa1,0xe8,0x9f,0x4d,0x94,0x56,0xad,0xf2,0x92,0xa6,0x81,0x34};s.Append(c,literal);for(int i=0;i<literal.Length;i++){bool wide=literal[i]>=0x81;if(wide)i++;int width=wide?2:1,height=wide?14:16,bits=wide?0xa5:0x5a;for(int y=0;y<height;y++)for(int x=0;x<8*width;x++)expectedCanvas[(40+row22+y)*640+8*col22+x]=(byte)((bits&(128>>(x%8)))==0?7:0);col22+=width;if(col22>56){col22=31;row22+=24;}}Check(s.Cursor.XByte==col22&&s.Cursor.Y==row22,"two literal22C calls inherit independent endpoint no implicit newline");for(int i=0;i<c.Length;i++)Check(c[i]==expectedCanvas[i],"consecutive literal22C independent glyphloops/full307200 no clear");}s.CompleteRestore();
        var print=typeof(JohnServiceRecordScreen).GetMethod("Print",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        foreach(int yy in new[]{384,385,386,387,400})foreach(bool wide in new[]{false,true}){byte[] actual=(byte[])original.Clone(),want=(byte[])original.Clone();int h=wide?14:16,w=wide?16:8;var endpoint=(JohnPostedQuoteCursor)print.Invoke(s,new object[]{actual,wide?new byte[]{0x81,0x31}:new byte[]{65},yy,400,24,31});if(yy+h<=400)for(int y=0;y<h;y++)for(int x=0;x<w;x++)want[(40+yy+y)*640+248+x]=(byte)(((wide?0xa5:0x5a)&(128>>(x%8)))==0?7:0);for(int i=0;i<actual.Length;i++)Check(actual[i]==want[i],"012E entireglyph admitted or suppressed no partial clipping");Check(endpoint.Y==yy&&endpoint.XByte==(wide?33:32),"suppressed glyph still advances sourcecursor");}
        c=(byte[])original.Clone();s.Open(c,face,new byte[0],24);var longText=new byte[220];for(int i=0;i<longText.Length;i++)longText[i]=65;s.Message(c,longText);before=(byte[])c.Clone();restored=s.RestoredTarget(c);int residue=0;for(int i=0;i<c.Length;i++){int x=i%640,y=i/640;byte want=x>=160&&x<472&&y>=232&&y<376?original[i]:before[i];Check(restored[i]==want,"native7DAC snapshot unchanged312x144 overflow not implicitlyrestored");if(y>=376&&restored[i]!=original[i])residue++;}Check(residue>0,"textbelowframe actuallydrawn andretained outsideoriginalsnapshot");s.Message(c,new byte[0]);for(int y=376;y<480;y++)for(int x=0;x<640;x++)Check(c[y*640+x]==before[y*640+x],"7FFC clear stillonly232..319 logical doesnoteraseoverflow");s.CompleteRestore();
        Console.WriteLine("PASS native012E PAT386387 ASCII384385 Y400 fullglyph suppression independent307200/cursor advancement and fixedsnapshot overflowresidue");
        Console.WriteLine("PASS service append56EE inheritedcursor/no-clear/wide-at56-Xgt56-wrap/independentfull307200PAT-ASCII/sequencepreflight success-failure cursor-canvas-snapshotatomic/overflowlimit "+checks+" assertions; boundednormaltext not DOS heap or Player");
    }
}
'@
Add-Type -TypeDefinition $source
[ServiceRecordOracle]::Run()

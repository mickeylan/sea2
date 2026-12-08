using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
namespace Sea2.Prototype
{
    // 56F5/57D8 lower7F06/909B/7F6E snapshot; NOT upper7ED8 hiring-chat frame.
    // Formatted original MESSAGE bytes are caller-owned. No admission/writes/RNG.
    public sealed class JohnCrewHireDialogue
    {
        readonly byte[] ui,clerk,player;readonly JohnCrewResources source;readonly Func<byte,byte[]> ascii;
        Func<int,byte[]> supplementalGlyph;
        public JohnCrewHireDialogue(Func<string,byte[]> load,Func<byte,byte[]> font,Func<int,byte[]> extraGlyph):this(load,font){supplementalGlyph=extraGlyph;}
        byte[] Glyph(int code){if(supplementalGlyph!=null)return supplementalGlyph(code);return source.Glyph(code);}
        readonly Dictionary<int,byte[]> names=new Dictionary<int,byte[]>();byte[] saved;
        public JohnPostedQuoteCursor Cursor {get;private set;}
        public JohnCrewHireDialogue(Func<string,byte[]> load,Func<byte,byte[]> font)
        {
            if(load==null||font==null)throw new ArgumentNullException();ascii=font;ui=load("john-dialogue-ui.bytes");Hash(ui,"ea344c06075324633a2c31c3eec147ad6021d98138844ee8dd3d819e1c2922ef");source=new JohnCrewResources(load("john-crew-resources.bytes"));
            byte[] slot7=load("john-slot7-ui.bytes");Hash(slot7,"f2f9daee7c6865a4eceb78080db4a77482d7b2fb30c20c011043ba492da16bd9");clerk=new byte[5120];Array.Copy(slot7,56+136*112+2*5120,clerk,0,5120);
            player=new JohnPortChatHiringScreen(ui,load("john-port-chat-hiring.bytes"),load("john-facility-entrances.bytes")).PlayerPortrait();
            byte[] extra=load("john-crew-hire-projection.bytes");Hash(extra,"cf15080557348ea8b77589100e29c73d6410075b57810ff518859db171fcf466");using(var r=new BinaryReader(new MemoryStream(extra,false))){r.ReadBytes(16);r.ReadBytes(r.ReadUInt16());r.ReadBytes(r.ReadUInt16());r.ReadBytes(12288);int n=r.ReadUInt16();for(int i=0;i<n;i++)names.Add(r.ReadUInt16(),r.ReadBytes(28));}
        }
        static void Hash(byte[] b,string expected){using(var h=SHA256.Create())if(b==null||BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant()!=expected)throw new InvalidDataException("Crew dialogue source identity");}
        static void Canvas(byte[] c){if(c==null||c.Length!=307200)throw new ArgumentException("Canvas640x480");}
        void Tile(byte[] c,int at,int x,int y,int width,int height){for(int yy=0;yy<height;yy++)for(int xx=0;xx<8*width;xx++){int color=0;for(int p=0;p<4;p++)color|=((ui[at+4*(yy%8)+p]>>(7-xx%8))&1)<<p;c[(y+yy)*640+x+xx]=(byte)color;}}
        JohnPostedQuoteCursor Print(byte[] c,byte[] raw)
        {
            var cursor=new JohnPostedQuoteCursor(raw,24,31,56,31,208);
            foreach(var cell in cursor.Cells){int height=cell.WidthBytes==2?14:16;if(cell.XByte<31||cell.XByte+cell.WidthBytes>58||cell.Y<208||cell.Y+height>320)throw new NotSupportedException("Crew lower dialogue bounds");byte[] glyph;if(cell.WidthBytes==2){if(!names.TryGetValue(cell.Code,out glyph))glyph=Glyph(cell.Code);}else glyph=ascii((byte)cell.Code);if(glyph==null||glyph.Length!=(cell.WidthBytes==2?28:8))throw new NotSupportedException("Crew lower dialogue glyph");for(int y=0;y<height;y++)for(int x=0;x<cell.WidthBytes*8;x++)c[(40+cell.Y+y)*640+8*cell.XByte+x]=(byte)(((glyph[cell.WidthBytes==2?2*y+x/8:y/2]>>(7-x%8))&1)==0?7:0);}
            return cursor;
        }
        public static int ClerkActor(byte[] state)
        {
            if(state==null||state.Length!=65536)throw new ArgumentException("DS64K");int actor=255;bool found=false;
            foreach(int job in new[]{3,4,5,2,6}){for(int i=0;i<30;i++){int a=state[0x2e1b+i];if(a==255)continue;actor=a;if(state[0x12b6+50*a+46]==job){found=true;break;}}if(found)break;}
            return actor;
        }
        public void Open(byte[] canvas,byte[] state,bool playerSpeaker,byte[] formatted,int sourceActor=-1,byte[] sourcePortrait=null)
        {
            Canvas(canvas);if(state==null||state.Length!=65536||formatted==null)throw new ArgumentException("Crew dialogue source");if(saved!=null)throw new InvalidOperationException("Crew lower snapshot owned");int actor=sourceActor>=0?sourceActor:(playerSpeaker?state[0x12b5]:ClerkActor(state));int at=0x12b6+50*actor;
            if(sourcePortrait!=null&&(sourcePortrait.Length!=5120||sourceActor<0||playerSpeaker))throw new ArgumentException("Explicit actor portrait64x80");
            // Source7F06 actors>=120 use caller-generated7E15, not stored face fields.
            if(actor<0||actor>255||(actor>=120&&sourcePortrait==null)||(sourcePortrait==null&&(playerSpeaker?actor!=0:((sourceActor<0&&actor!=69)||(state[at+26]|state[at+27]<<8)!=31))))throw new NotSupportedException("Only actualplayer0/fixedportrait31 lower dialogue recovered");
            byte[] c=(byte[])canvas.Clone();Tile(c,0x2c20,160,232,1,8);Tile(c,0x2ca0,168,232,37,8);Tile(c,0x2c40,464,232,1,8);Tile(c,0x2cc0,160,240,1,128);Tile(c,0x2ce0,464,240,1,128);for(int y=240;y<368;y++)for(int x=168;x<464;x++)c[y*640+x]=7;Tile(c,0x2c60,160,368,1,8);Tile(c,0x2d00,168,368,37,8);Tile(c,0x2c80,464,368,1,8);byte[] face=sourcePortrait??(playerSpeaker?player:clerk);for(int y=0;y<80;y++)Array.Copy(face,64*y,c,(248+y)*640+176,64);
            var cursor=Print(c,formatted);saved=(byte[])canvas.Clone();Cursor=cursor;Array.Copy(c,canvas,c.Length);
        }
        public void Replace(byte[] canvas,byte[] formatted)
        {
            Canvas(canvas);if(saved==null)throw new InvalidOperationException("Crew lower snapshot not owned");byte[] c=(byte[])canvas.Clone();for(int y=248;y<360;y++)for(int x=248;x<464;x++)c[y*640+x]=7;var cursor=Print(c,formatted);Cursor=cursor;Array.Copy(c,canvas,c.Length);
        }
        public byte[] RestoredTarget(byte[] canvas){Canvas(canvas);if(saved==null)throw new InvalidOperationException("Crew lower snapshot not owned");byte[] c=(byte[])canvas.Clone();for(int y=0;y<144;y++)Array.Copy(saved,(232+y)*640+160,c,(232+y)*640+160,312);return c;}
        public void CompleteRestore(){if(saved==null)throw new InvalidOperationException("Crew lower snapshot not owned");saved=null;}
    }
}

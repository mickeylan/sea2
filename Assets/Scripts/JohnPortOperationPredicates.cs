using System;
namespace Sea2.Prototype
{
    // Read-only projection of locally authenticated operation owner predicates.
    // C8E external table is deliberately supplied by caller, never guessed from DS.
    public static class JohnPortOperationPredicates
    {
        public static int Mask(byte[] s,int id,bool externalC8EFirstWordIsFFFF)
        {
            if(s==null||s.Length!=65536)throw new ArgumentException("DS65536");
            // 5C58 dereferences current fleet pointer C2D4. Recomputing a fleet
            // from actor ID would hide incomplete initialization or stale pointers.
            int fleet=(s[0xc2d4]|s[0xc2d5]<<8)+43;
            if(fleet+90>65536)throw new NotSupportedException("Source fleet pointer outside DS");
            bool ships=false,cargo=false,crew=false,markers=false,service=false;
            for(int i=0;i<10;i++)if((s[fleet+9*i+8]&0x30)==0x10){ships=true;for(int j=0;j<5;j++)if(s[0x52d4+30*i+0x16+j]!=255)cargo=true;}
            for(int i=0;i<30;i++)if(s[0x2e1b+i]!=255)crew=true;
            for(int i=0;i<20;i++)if(s[0x2e57+i]!=255)markers=true;
            for(int i=0;i<100;i++){int f=s[0x7f8c+7*i+6];if((f&0x80)==0&&(f&0x40)!=0&&(f&0x20)!=0)service=true;}
            int mask=0;
            if(id==0x1a){if(!ships)mask|=0x33;else if(!cargo)mask|=0x30;if(s[0x100e]==0&&s[0x100f]==0)mask|=0x80;if(externalC8EFirstWordIsFFFF)mask|=0x100;if(s[0xcae]==255)mask|=0x200;if(!service)mask|=0x40;}
            else if(id==0x1b){if(!ships)mask|=0x3d;if(!crew)mask|=2;}
            else if(id==0x1c){if(s[0xcae]!=255)mask|=7;if(!ships)mask|=0x18;if(!crew)mask|=0x20;}
            else if(id==0x1d||id==0x2e){if((s[0x1005]&0x18)!=0)mask|=7;if(s[0xcae]!=255)mask|=15;if(!markers)mask|=16;}
            else if(id!=0x14)throw new NotSupportedException("Unverified operation owner");
            return mask;
        }
    }
}

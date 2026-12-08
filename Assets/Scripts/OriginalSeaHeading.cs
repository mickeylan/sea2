using System;
namespace Sea2.Prototype
{
    // MAIN3197C: attempt heading, clockwise neighbour, anticlockwise neighbour.
    // This only owns direction ordering. The caller MUST implement original
    // speed/subcell/collision rules and roll back failed proposals itself.
    // No city side-slide, terrain bypass, frame clock or coordinate scaling.
    public static class OriginalSeaHeading
    {
        static readonly int[] X={0,1,1,1,0,-1,-1,-1};
        static readonly int[] Y={-1,-1,0,1,1,1,0,-1};
        public static int DeltaX(int heading){Check(heading);return X[heading];}
        public static int DeltaY(int heading){Check(heading);return Y[heading];}
        static void Check(int heading)
        {if(heading<0||heading>=8)throw new ArgumentOutOfRangeException("heading");}
        // Raw31728 returns AX==0 on success (319F7/31A12/31A2D JE31A3B).
        // Keep the inversion explicit at this boundary, not in every consumer.
        public static int TryReturnCodes(byte currentPort,int heading,Func<int,ushort> originalStep,Action allBlocked)
        {
            if(heading<0||heading>8)throw new ArgumentOutOfRangeException("heading");
            if(currentPort!=255||heading==8)return 8;
            if(originalStep==null)throw new ArgumentNullException("originalStep");
            return TryDirections(currentPort,heading,delegate(int h){return originalStep(h)==0;},allBlocked);
        }
        // 8 is a genuine no-heading sentinel, not north. A city never probes.
        // Return attempted successful direction, or8. This does NOT assert that
        // the stored heading itself changes when the alternate proposal succeeds.
        public static int TryDirections(byte currentPort,int heading,Func<int,bool> tryOriginalStep,Action allBlocked)
        {
            if(heading<0||heading>8)throw new ArgumentOutOfRangeException("heading");
            if(currentPort!=255||heading==8)return 8;
            if(tryOriginalStep==null)throw new ArgumentNullException("tryOriginalStep");
            if(allBlocked==null)throw new ArgumentNullException("allBlocked");
            if(tryOriginalStep(heading))return heading;
            int clockwise=(heading+1)&7;if(tryOriginalStep(clockwise))return clockwise;
            int anticlockwise=(heading+7)&7;if(tryOriginalStep(anticlockwise))return anticlockwise;
            allBlocked();return 8;
        }
    }
}

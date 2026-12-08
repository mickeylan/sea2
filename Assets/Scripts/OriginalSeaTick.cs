using System;
namespace Sea2.Prototype
{
    public sealed class OriginalSeaTickResult
    {
        readonly byte[] state;
        public byte[] State { get { return (byte[])state.Clone(); } }
        // Captured at the post-fleet gate, not reinterpreted after player/wait.
        public ushort ExitCode { get; private set; }
        public bool Interrupted { get { return ExitCode!=0; } }
        internal OriginalSeaTickResult(byte[] ds,ushort exitCode)
        {state=(byte[])ds.Clone();ExitCode=exitCode;}
    }
    // One supplied sea-tick contract only; not a fleet/player implementation.
    // Owners (including battle) share the working DS. No cached clock restore,
    // calendar rollover, movement, damage, real timer or normal-John bypass.
    public static class OriginalSeaTick
    {
        public static OriginalSeaTickResult Run(byte[] ds,Action<byte[]> setTimer,
            Action<byte[]> fleet70Owner,Action<byte[]> playerOwner,Action<byte[]> waitTimer)
        {
            if(ds==null||ds.Length!=65536)throw new ArgumentException("DS65536 required","ds");
            if(setTimer==null)throw new ArgumentNullException("setTimer");
            if(fleet70Owner==null)throw new ArgumentNullException("fleet70Owner");
            if(playerOwner==null)throw new ArgumentNullException("playerOwner");
            if(waitTimer==null)throw new ArgumentNullException("waitTimer");
            var work=(byte[])ds.Clone();
            // Timer command/count and the internal 70-fleet loop remain caller-owned.
            setTimer(work);
            fleet70Owner(work);
            ushort exitCode=(ushort)(work[0x3ea]|(work[0x3eb]<<8));
            if(exitCode!=0)return new OriginalSeaTickResult(work,exitCode);
            playerOwner(work);
            work[0x535]=unchecked((byte)(work[0x535]+1));
            waitTimer(work);
            return new OriginalSeaTickResult(work,0);
        }
    }
}

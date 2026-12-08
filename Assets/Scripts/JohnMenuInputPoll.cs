using System;
namespace Sea2.Prototype
{
    // 13D90 outer poll versus13DAB held-inner owner. A rendered frame is merely
    // a scheduling slice; releasing a held click must not invent an outer poll.
    public sealed class JohnMenuInputPoll
    {
        public bool HoldingMouse { get; private set; }
        public bool Step(JohnRandomTimeline owner,bool mousePressed,bool mouseDown)
        {
            if(owner==null)throw new ArgumentNullException("owner");
            if(HoldingMouse)
            {
                if(!mousePressed)HoldingMouse=false;
                return false;
            }
            owner.PollMenuInput(delegate { return 0; });
            if(mousePressed && mouseDown)HoldingMouse=true;
            return true;
        }
        // Draining keys/held-button status are not13D90 and have no RNG owner.
        // Preserve held phase across menu navigation; only release ends it.
    }
}

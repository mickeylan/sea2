namespace Sea2.Prototype
{
    // Modern keyboard compatibility for explicit two-choice dialogs; not a source poll/RNG owner.
    public sealed class ConfirmationKeyboard
    {
        public bool YesSelected { get; private set; }
        public ConfirmationKeyboard(){Reset();}
        public void Reset(){YesSelected=true;}
        public bool? Key(int key)
        {
            if(key==9 || (key>=28 && key<=31)){YesSelected=!YesSelected;return null;}
            if(key==13)return YesSelected;
            if(key==27 || key==110 || key==78)return false;
            if(key==121 || key==89)return true;
            return null;
        }
    }
}

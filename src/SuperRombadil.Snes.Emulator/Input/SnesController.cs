namespace SuperRombadil;

public class SnesController
{
    private SnesButtons current;
    private ushort shift;
    private int shiftCount;
    private bool strobe;

    public ushort CurrentMask => (ushort)current;

    public void SetButtons(SnesButtons buttons) => current = buttons;

    public void Reset()
    {
        shift = 0;
        shiftCount = 0;
        strobe = false;
    }

    public void WriteStrobe(bool value)
    {
        if (strobe && !value)
            Latch();

        strobe = value;

        if (strobe)
            Latch();
    }

    public byte ReadSerial()
    {
        if (strobe)
            return (byte)(((ushort)current >> 15) & 1);

        if (shiftCount >= 16)
            return 1;

        byte bit = (byte)((shift >> 15) & 1);
        shift <<= 1;
        shiftCount++;
        return bit;
    }

    private void Latch()
    {
        shift = (ushort)current;
        shiftCount = 0;
    }
}

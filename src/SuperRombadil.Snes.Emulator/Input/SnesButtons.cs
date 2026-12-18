namespace SuperRombadil;

[Flags]
public enum SnesButtons : ushort
{
    None = 0,
    R = 1 << 4,
    L = 1 << 5,
    X = 1 << 6,
    A = 1 << 7,
    Right = 1 << 8,
    Left = 1 << 9,
    Down = 1 << 10,
    Up = 1 << 11,
    Start = 1 << 12,
    Select = 1 << 13,
    Y = 1 << 14,
    B = 1 << 15,
}

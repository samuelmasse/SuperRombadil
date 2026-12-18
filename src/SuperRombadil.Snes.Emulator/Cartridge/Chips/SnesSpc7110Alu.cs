namespace SuperRombadil;

public static class SnesSpc7110Alu
{
    public static void WriteDataPortReg(byte[] regs, int r, byte value, Func<uint, byte> readDataRom)
    {
        regs[r] = r == 0x18 ? (byte)(value & 0x7F) : value;

        switch (r)
        {
            case 0x13: RefreshDataPort(regs, readDataRom); break;
            case 0x14:
                if ((regs[0x18] >> 5) == 1)
                    ApplyDataPortAdjust(regs, readDataRom);
                break;
            case 0x15:
                if ((regs[0x18] & 2) != 0)
                    RefreshDataPort(regs, readDataRom);
                if ((regs[0x18] >> 5) == 2)
                    ApplyDataPortAdjust(regs, readDataRom);
                break;
            case 0x18: RefreshDataPort(regs, readDataRom); break;
        }
    }

    public static void RefreshDataPort(byte[] regs, Func<uint, byte> readDataRom)
    {
        uint offset = GetDataOffset(regs);
        int adjust = (regs[0x18] & 2) != 0 ? GetSignedOrUnsigned(regs[0x14], regs[0x15], (regs[0x18] & 8) != 0) : 0;
        regs[0x10] = readDataRom((uint)(offset + adjust));
    }

    public static void IncrementDataPort4810(byte[] regs, Func<uint, byte> readDataRom)
    {
        int stride = (regs[0x18] & 1) != 0 ? GetSignedOrUnsigned(regs[0x16], regs[0x17], (regs[0x18] & 4) != 0) : 1;

        if ((regs[0x18] & 16) == 0)
        {
            SetDataOffset(regs, (uint)(GetDataOffset(regs) + stride));
        }
        else
        {
            int adjust = GetSignedOrUnsigned(regs[0x14], regs[0x15], (regs[0x18] & 8) != 0) + stride;
            regs[0x14] = (byte)adjust;
            regs[0x15] = (byte)(adjust >> 8);
        }

        RefreshDataPort(regs, readDataRom);
    }

    public static void ApplyDataPortAdjust(byte[] regs, Func<uint, byte> readDataRom)
    {
        int adjust = GetSignedOrUnsigned(regs[0x14], regs[0x15], (regs[0x18] & 8) != 0);
        SetDataOffset(regs, (uint)(GetDataOffset(regs) + adjust));
        RefreshDataPort(regs, readDataRom);
    }

    public static void RunMultiply(byte[] regs)
    {
        uint result;

        if ((regs[0x2E] & 1) != 0)
        {
            short a = (short)(regs[0x20] | (regs[0x21] << 8));
            short b = (short)(regs[0x24] | (regs[0x25] << 8));
            result = (uint)(a * b);
        }
        else
        {
            ushort a = (ushort)(regs[0x20] | (regs[0x21] << 8));
            ushort b = (ushort)(regs[0x24] | (regs[0x25] << 8));
            result = (uint)(a * b);
        }

        StoreAluResult(regs, result, 0, writeRemainder: false);
        regs[0x2F] = 0x01;
    }

    public static void RunDivide(byte[] regs)
    {
        uint q;
        ushort rem;

        if ((regs[0x2E] & 1) != 0)
        {
            int dividend = regs[0x20] | (regs[0x21] << 8) | (regs[0x22] << 16) | (regs[0x23] << 24);
            short divisor = (short)(regs[0x26] | (regs[0x27] << 8));

            if (divisor != 0)
            {
                long ql = (long)dividend / divisor;
                long rl = (long)dividend % divisor;
                q = (uint)ql;
                rem = (ushort)rl;
            }
            else
            {
                q = 0;
                rem = (ushort)dividend;
            }
        }
        else
        {
            uint dividend = (uint)(regs[0x20] | (regs[0x21] << 8) | (regs[0x22] << 16) | (regs[0x23] << 24));
            ushort divisor = (ushort)(regs[0x26] | (regs[0x27] << 8));
            q = divisor != 0 ? dividend / divisor : 0;
            rem = divisor != 0 ? (ushort)(dividend % divisor) : (ushort)dividend;
        }

        StoreAluResult(regs, q, rem, writeRemainder: true);
        regs[0x2F] = 0x00;
    }

    public static void FillDcuTile(byte[] regs, byte[] dcuTile, SnesSpc7110Decompressor decompressor)
    {
        int bpp = decompressor.Bpp;
        int seek = (regs[0x0B] & 1) != 0 ? regs[0x07] : 1;

        for (int row = 0; row < 8; row++)
        {
            uint res = decompressor.Result;

            if (bpp == 1)
            {
                dcuTile[row] = (byte)res;
            }
            else if (bpp == 2)
            {
                dcuTile[(row * 2) + 0] = (byte)res;
                dcuTile[(row * 2) + 1] = (byte)(res >> 8);
            }
            else
            {
                dcuTile[(row * 2) + 0] = (byte)res;
                dcuTile[(row * 2) + 1] = (byte)(res >> 8);
                dcuTile[(row * 2) + 16] = (byte)(res >> 16);
                dcuTile[(row * 2) + 17] = (byte)(res >> 24);
            }

            for (int i = 0; i < seek; i++)
                decompressor.Decode();
        }
    }

    private static void StoreAluResult(byte[] regs, uint result, ushort rem, bool writeRemainder)
    {
        regs[0x28] = (byte)result;
        regs[0x29] = (byte)(result >> 8);
        regs[0x2A] = (byte)(result >> 16);
        regs[0x2B] = (byte)(result >> 24);

        if (writeRemainder)
        {
            regs[0x2C] = (byte)rem;
            regs[0x2D] = (byte)(rem >> 8);
        }
    }

    private static uint GetDataOffset(byte[] regs) => (uint)(regs[0x11] | (regs[0x12] << 8) | (regs[0x13] << 16));

    private static void SetDataOffset(byte[] regs, uint offset)
    {
        regs[0x11] = (byte)offset;
        regs[0x12] = (byte)(offset >> 8);
        regs[0x13] = (byte)(offset >> 16);
    }

    private static int GetSignedOrUnsigned(byte lo, byte hi, bool signed)
    {
        ushort raw = (ushort)(lo | (hi << 8));
        return signed ? (short)raw : raw;
    }
}

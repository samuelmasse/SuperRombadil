namespace SuperRombadil;

internal static class SuperRombadilSyntheticRoms
{
    public static byte[] BuildCpuLoopRom()
    {
        var rom = CreateLoRom("BENCH CPU 65C816     ");
        int p = 0;
        Emit(rom, ref p, 0x78, 0x18, 0xFB);                   // SEI; CLC; XCE (native mode)
        Emit(rom, ref p, 0xC2, 0x30);                         // REP #$30 (16-bit A/X/Y)
        Emit(rom, ref p, 0xA9, 0xFF, 0x1F, 0x1B);             // LDA #$1FFF; TCS
        Emit(rom, ref p, 0xE2, 0x20);                         // SEP #$20 (8-bit A)
        Emit(rom, ref p, 0xA9, 0x8F, 0x8D, 0x00, 0x21);       // LDA #$8F; STA $2100 (forced blank)
        Emit(rom, ref p, 0xA9, 0x00, 0x8D, 0x00, 0x42);       // LDA #$00; STA $4200 (NMI off)
        Emit(rom, ref p, 0xC2, 0x30);                         // REP #$30 (16-bit A/X/Y)
        Emit(rom, ref p, 0xA2, 0x00, 0x00);                   // LDX #$0000
        int initLoop = p;
        Emit(rom, ref p, 0x8A, 0x49, 0xA5, 0x5A);             // TXA; EOR #$5AA5
        Emit(rom, ref p, 0x95, 0x00);                         // STA $00,X
        Emit(rom, ref p, 0xE8, 0xE8);                         // INX; INX
        Emit(rom, ref p, 0xE0, 0x00, 0x01);                   // CPX #$0100
        Emit(rom, ref p, 0xD0, (byte)(initLoop - (p + 2)));   // BNE initLoop
        int mainLoop = p;
        Emit(rom, ref p, 0xA2, 0x00, 0x00);                   // LDX #$0000
        Emit(rom, ref p, 0xA9, 0x34, 0x12);                   // LDA #$1234
        int inner = p;
        Emit(rom, ref p, 0x75, 0x00);                         // ADC $00,X
        Emit(rom, ref p, 0x55, 0x00);                         // EOR $00,X
        Emit(rom, ref p, 0x6A);                               // ROR A
        Emit(rom, ref p, 0x95, 0x00);                         // STA $00,X
        Emit(rom, ref p, 0xE8, 0xE8);                         // INX; INX
        Emit(rom, ref p, 0xE0, 0x00, 0x01);                   // CPX #$0100
        Emit(rom, ref p, 0xD0, (byte)(inner - (p + 2)));      // BNE inner
        ushort mainAddr = (ushort)(0x8000 + mainLoop);
        Emit(rom, ref p, 0x4C, (byte)mainAddr, (byte)(mainAddr >> 8)); // JMP mainLoop
        SetVectors(rom, 0x8000, 0x8000);
        return rom;
    }

    public static byte[] BuildPpuMode1Rom() => BuildPpuStressRom("BENCH PPU MODE1      ", mode7: false);

    public static byte[] BuildPpuMode7Rom() => BuildPpuStressRom("BENCH PPU MODE7      ", mode7: true);

    private static byte[] BuildPpuStressRom(string title, bool mode7)
    {
        var rom = CreateLoRom(title);
        int p = 0;
        Emit(rom, ref p, 0x78, 0x18, 0xFB);                   // SEI; CLC; XCE
        Emit(rom, ref p, 0xC2, 0x10, 0xE2, 0x20);             // REP #$10 (16-bit X/Y); SEP #$20 (8-bit A)
        Emit(rom, ref p, 0xA9, 0x80, 0x8D, 0x00, 0x21);       // Forced blank
        Emit(rom, ref p, 0xA9, 0x80, 0x8D, 0x15, 0x21);       // VMAIN = $80 (word increment)
        Emit(rom, ref p, 0xA9, 0x00, 0x8D, 0x16, 0x21, 0x8D, 0x17, 0x21); // VMADD = 0

        // Fill 32 KB of VRAM with non-zero tile + tilemap patterns so all layers/Mode 7 render rich pixels.
        Emit(rom, ref p, 0xA2, 0x00, 0x40);                   // LDX #$4000 (16K words)
        int vramLoop = p;
        Emit(rom, ref p, 0x8A, 0x49, 0x5A, 0x8D, 0x18, 0x21); // TXA; EOR #$5A; STA $2118
        Emit(rom, ref p, 0xEB, 0x49, 0xA5, 0x8D, 0x19, 0x21); // XBA; EOR #$A5; STA $2119
        Emit(rom, ref p, 0xCA);                               // DEX
        Emit(rom, ref p, 0xD0, (byte)(vramLoop - (p + 2)));   // BNE vramLoop

        // Populate all 256 CGRAM colors with distinct BGR555 values.
        Emit(rom, ref p, 0xA9, 0x00, 0x8D, 0x21, 0x21);       // CGADD = 0
        Emit(rom, ref p, 0xA2, 0x00, 0x01);                   // LDX #$0100
        int cgLoop = p;
        Emit(rom, ref p, 0x8A, 0x18, 0x69, 0x1F, 0x8D, 0x22, 0x21);
        Emit(rom, ref p, 0x8A, 0x49, 0x55, 0x29, 0x7F, 0x8D, 0x22, 0x21);
        Emit(rom, ref p, 0xCA);
        Emit(rom, ref p, 0xD0, (byte)(cgLoop - (p + 2)));

        // Populate 128 OAM sprites across the screen.
        Emit(rom, ref p, 0xA9, 0x00, 0x8D, 0x02, 0x21, 0x8D, 0x03, 0x21); // OAMADD = 0
        Emit(rom, ref p, 0xA2, 0x80, 0x00);                   // LDX #128
        int oamLoop = p;
        Emit(rom, ref p, 0x8A, 0x0A, 0x8D, 0x04, 0x21);       // X = i*2
        Emit(rom, ref p, 0x8A, 0x29, 0x7F, 0x18, 0x69, 0x20, 0x8D, 0x04, 0x21); // Y
        Emit(rom, ref p, 0x8A, 0x8D, 0x04, 0x21);             // tile
        Emit(rom, ref p, 0xA9, 0x32, 0x8D, 0x04, 0x21);       // attr
        Emit(rom, ref p, 0xCA);
        Emit(rom, ref p, 0xD0, (byte)(oamLoop - (p + 2)));

        if (mode7)
        {
            Emit(rom, ref p, 0xA9, 0x07, 0x8D, 0x05, 0x21);   // BGMODE = 7
            Emit(rom, ref p, 0xA9, 0x00, 0x8D, 0x1B, 0x21, 0xA9, 0x01, 0x8D, 0x1B, 0x21); // M7A = $0100
            Emit(rom, ref p, 0xA9, 0x20, 0x8D, 0x1C, 0x21, 0xA9, 0x00, 0x8D, 0x1C, 0x21); // M7B = $0020
            Emit(rom, ref p, 0xA9, 0xE0, 0x8D, 0x1D, 0x21, 0xA9, 0xFF, 0x8D, 0x1D, 0x21); // M7C = $FFE0
            Emit(rom, ref p, 0xA9, 0x00, 0x8D, 0x1E, 0x21, 0xA9, 0x01, 0x8D, 0x1E, 0x21); // M7D = $0100
            Emit(rom, ref p, 0xA9, 0x11, 0x8D, 0x2C, 0x21);   // TM = BG1 + OBJ
            Emit(rom, ref p, 0xA9, 0x01, 0x8D, 0x2D, 0x21);   // TS = BG1
        }
        else
        {
            Emit(rom, ref p, 0xA9, 0x01, 0x8D, 0x05, 0x21);   // BGMODE = 1
            Emit(rom, ref p, 0xA9, 0x10, 0x8D, 0x07, 0x21);   // BG1SC
            Emit(rom, ref p, 0xA9, 0x14, 0x8D, 0x08, 0x21);   // BG2SC
            Emit(rom, ref p, 0xA9, 0x18, 0x8D, 0x09, 0x21);   // BG3SC
            Emit(rom, ref p, 0xA9, 0x21, 0x8D, 0x0B, 0x21);   // BG12NBA
            Emit(rom, ref p, 0xA9, 0x03, 0x8D, 0x0C, 0x21);   // BG34NBA
            Emit(rom, ref p, 0xA9, 0x17, 0x8D, 0x2C, 0x21);   // TM = BG1+BG2+BG3+OBJ
            Emit(rom, ref p, 0xA9, 0x06, 0x8D, 0x2D, 0x21);   // TS = BG2+BG3
        }

        // Enable half-color-math blending and turn display on at full brightness with NMI enabled.
        Emit(rom, ref p, 0xA9, 0x02, 0x8D, 0x30, 0x21);       // CGWSEL = subscreen add
        Emit(rom, ref p, 0xA9, 0x57, 0x8D, 0x31, 0x21);       // CGADSUB = half add on BG1..3+OBJ
        Emit(rom, ref p, 0xA9, 0x0F, 0x8D, 0x00, 0x21);       // INIDISP = full brightness
        Emit(rom, ref p, 0xA9, 0x81, 0x8D, 0x00, 0x42);       // NMITIMEN = NMI + auto-joy

        int idle = p;
        Emit(rom, ref p, 0xE6, 0x10);                         // INC $10
        Emit(rom, ref p, 0xA5, 0x10, 0x45, 0x11, 0x85, 0x12); // LDA $10; EOR $11; STA $12
        ushort idleAddr = (ushort)(0x8000 + idle);
        Emit(rom, ref p, 0x4C, (byte)idleAddr, (byte)(idleAddr >> 8));

        // NMI handler scrolls BG1/BG2/Mode7 each frame.
        ushort nmiAddr = (ushort)(0x8000 + p);
        Emit(rom, ref p, 0x48);                               // PHA
        Emit(rom, ref p, 0xAD, 0x10, 0x42);                   // LDA $4210 (ack NMI)
        Emit(rom, ref p, 0xE6, 0x11);                         // INC $11
        Emit(rom, ref p, 0xA5, 0x11);                         // LDA $11
        Emit(rom, ref p, 0x8D, 0x0D, 0x21, 0x9C, 0x0D, 0x21); // BG1HOFS = $11
        Emit(rom, ref p, 0x8D, 0x0E, 0x21, 0x9C, 0x0E, 0x21); // BG1VOFS = $11
        Emit(rom, ref p, 0x8D, 0x0F, 0x21, 0x9C, 0x0F, 0x21); // BG2HOFS = $11
        Emit(rom, ref p, 0x68, 0x40);                         // PLA; RTI

        SetVectors(rom, 0x8000, nmiAddr);
        return rom;
    }

    private static byte[] CreateLoRom(string title)
    {
        var rom = new byte[0x8000];
        const int hdr = 0x7FC0;

        for (int i = 0; i < 21; i++)
            rom[hdr + i] = (byte)(i < title.Length ? title[i] : ' ');

        rom[hdr + 0x15] = 0x20; // LoROM
        rom[hdr + 0x16] = 0x00; // ROM only
        rom[hdr + 0x17] = 0x05; // 32 KB
        rom[hdr + 0x18] = 0x00; // No SRAM
        rom[hdr + 0x19] = 0x01; // NTSC
        rom[hdr + 0x1C] = 0xFF;
        rom[hdr + 0x1D] = 0xFF;
        rom[hdr + 0x1E] = 0x00;
        rom[hdr + 0x1F] = 0x00;
        return rom;
    }

    private static void SetVectors(byte[] rom, ushort reset, ushort nmi)
    {
        WriteU16(rom, 0x7FEA, nmi);   // Native NMI
        WriteU16(rom, 0x7FFA, nmi);   // Emulation NMI
        WriteU16(rom, 0x7FFC, reset); // Reset
    }

    private static void WriteU16(byte[] rom, int offset, ushort value)
    {
        rom[offset] = (byte)value;
        rom[offset + 1] = (byte)(value >> 8);
    }

    private static void Emit(byte[] rom, ref int offset, params byte[] bytes)
    {
        bytes.AsSpan().CopyTo(rom.AsSpan(offset));
        offset += bytes.Length;
    }
}

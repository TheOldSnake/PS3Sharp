namespace PS3Sharp.Cell.Spu
{
    internal readonly struct SpuInstruction
    {
        internal const int Se10Shift = 32 - 10;
        internal const int Se7Shift = 32 - 7;

        internal readonly int Raw { get; init; }

        // RR and R17: 11-bit Opcode
        internal readonly RR17 RR17Op => (RR17)((Raw >> 21) & 0x7FF);

        // RI8: 10-bit Opcode
        internal readonly RI8 RI8Op => (RI8)((Raw >> 22) & 0x3FF);

        // RI16: 9-bit Opcode
        internal readonly RI16 RI16Op => (RI16)((Raw >> 23) & 0x1FF);

        // RI10: 8-bit Opcode
        internal readonly RI10 RI10Op => (RI10)((Raw >> 24) & 0xFF);

        // RI18: 7-bit Opcode
        internal readonly RI18 RI18Op => (RI18)((Raw >> 25) & 0x7F);

        // RRR: 4-bit Opcode
        internal readonly RRR RRROp => (RRR)((Raw >> 28) & 0xF);

        internal readonly int RtLo => Raw & 0x7F;
        internal readonly int Rc => Raw & 0x7F;
        internal readonly int Ra => (Raw >> 7) & 0x7F;
        internal readonly int Ca => (Raw >> 7) & 0x7F;
        internal readonly int I18 => (Raw >> 7) & 0x3FFFF;
        internal readonly int I16 => (Raw >> 7) & 0xFFFF;
        internal readonly int I10 => (Raw >> 14) & 0x3FF;
        internal readonly int Rb => (Raw >> 14) & 0x7F;
        internal readonly int I7 => (Raw >> 14) & 0x7F;
        internal readonly int I8 => (Raw >> 14) & 0xFF;
        internal readonly int E => (Raw >> 18) & 0x1;
        internal readonly int D => (Raw >> 19) & 0x1;
        internal readonly int RtHi => (Raw >> 21) & 0x7F;

        internal readonly int SeI16 => (short)I16;
        internal readonly int SeI10 => (I10 << Se10Shift) >> Se10Shift;
        internal readonly int SeI7 => (I7 << Se7Shift) >> Se7Shift;
    }

    // 11-bit Opcodes
    internal enum RR17 : int
    {
        Stop = 0x000,
        Lnop = 0x001,
        Sync = 0x002,
        DSync = 0x003,
        Rdch = 0x00D,
        Rdchcnt = 0x00F,
        Sf = 0x040,
        Or = 0x041,
        Bg = 0x042,
        Sfh = 0x048,
        Nor = 0x049,
        Absdb = 0x053,
        Rot = 0x058,
        Rotm = 0x059,
        Rotma = 0x05A,
        Shl = 0x05B,
        Roth = 0x05C,
        Rothm = 0x05D,
        Rotmah = 0x05E,
        Shlh = 0x05F,
        Roti = 0x078,
        Rotmi = 0x079,
        Rotmai = 0x07A,
        Shli = 0x07B,
        Rothi = 0x07C,
        Rothmi = 0x07D,
        Rotmahi = 0x07E,
        Shlhi = 0x07F,
        A = 0x0C0,
        And = 0x0C1,
        Cg = 0x0C2,
        Ah = 0x0C8,
        Nand = 0x0C9,
        Avgb = 0x0D3,
        Wrch = 0x10D,
        Biz = 0x128,
        Binz = 0x129,
        Bihz = 0x12A,
        Bihnz = 0x12B,
        Stqx = 0x144,
        Bi = 0x1A8,
        Bisl = 0x1A9,
        Hbr = 0x1AC,
        Gb = 0x1B0,
        Gbh = 0x1B1,
        Gbb = 0x1B2,
        Fsm = 0x1B4,
        Fsmh = 0x1B5,
        Fsmb = 0x1B6,
        Lqx = 0x1C4,
        Rotqbybi = 0x1CC,
        Shlqbybi = 0x1CF,
        Rotqmbybi = 0x1CD,
        Cbx = 0x1D4,
        Chx = 0x1D5,
        Cwx = 0x1D6,
        Rotqbi = 0x1D8,
        Rotqmbi = 0x1D9,
        Shlqbi = 0x1DB,
        Rotqby = 0x1DC,
        Rotqmby = 0x1DD,
        Shlqby = 0x1DF,
        Orx = 0x1F0,
        Cbd = 0x1F4,
        Chd = 0x1F5,
        Cwd = 0x1F6,
        Cdd = 0x1F7,
        Rotqbii = 0x1F8,
        Rotqmbii = 0x1F9,
        Shlqbii = 0x1FB,
        Rotqbyi = 0x1FC,
        Rotqmbyi = 0x1FD,
        Shlqbyi = 0x1FF,
        Nop = 0x201,
        Cgt = 0x240,
        Xor = 0x241,
        Eqv = 0x249,
        Cgth = 0x248,
        Cgtb = 0x250,
        Sumb = 0x253,
        Clz = 0x2A5,
        Xswd = 0x2A6,
        Xshw = 0x2AE,
        Cntb = 0x2B4,
        Xsbh = 0x2B6,
        Clgt = 0x2C0,
        Andc = 0x2C1,
        Fcgt = 0x2C2,
        Fa = 0x2C4,
        Fm = 0x2C6,
        Clgth = 0x2C8,
        Orc = 0x2C9,
        Clgtb = 0x2D0,
        Addx = 0x340,
        Sfx = 0x341,
        Cgx = 0x342,
        Bgx = 0x343,
        Mpyhha = 0x346,
        Mpyhhau = 0x34E,
        Fscrrd = 0x398,
        Fscrwr = 0x3BA,
        Ceq = 0x3C0,
        Fceq = 0x3C2,
        Mpy = 0x3C4,
        Mpyh = 0x3C5,
        Mpyhh = 0x3C6,
        Mpys = 0x3C7,
        Ceqh = 0x3C8,
        Mpyu = 0x3CC,
        Mpyhhu = 0x3CE,
        Ceqb = 0x3D0,
    }

    // 10-bit Opcodes
    internal enum RI8 : int
    {
        Cflts = 0x1D8,
        Cfltu = 0x1D9,
        Csflt = 0x1DA,
        Cuflt = 0x1DB
    }

    // 9-bit Opcodes
    internal enum RI16 : int
    {
        Brz = 0x040,
        Stqa = 0x041,
        Brnz = 0x042,
        Brhz = 0x044,
        Brhnz = 0x046,
        Stqr = 0x047,
        Br = 0x064,
        Fsmbi = 0x065,
        Brsl = 0x066,
        Lqa = 0x061,
        Lqr = 0x067,
        Il = 0x081,
        Ilhu = 0x082,
        Ilh = 0x083,
        Iohl = 0x0C1,
    }

    // 8-bit Opcodes
    internal enum RI10 : int
    {
        Ori = 0x04,
        Orhi = 0x05,
        Sfi = 0x0C,
        Sfhi = 0x0D,
        Andi = 0x14,
        Andhi = 0x15,
        Andbi = 0x16,
        Ai = 0x1C,
        Ahi = 0x1D,
        Stqd = 0x24,
        Lqd = 0x34,
        Xori = 0x44,
        Xorhi = 0x45,
        Cgti = 0x4C,
        Cgthi = 0x4D,
        Cgtbi = 0x4E,
        Clgti = 0x5C,
        Clgthi = 0x5D,
        Clgtbi = 0x5E,
        Hlgti = 0x5F,
        Mpyi = 0x74,
        Mpyui = 0x75,
        Ceqi = 0x7C,
        Ceqhi = 0x7D,
        Ceqbi = 0x7E,
        Heqi = 0x7F,
    }

    // 7-bit Opcodes
    internal enum RI18 : int
    {
        Hbrr = 0x09,
        Ila = 0x21,
    }

    // 4-bit Opcodes
    internal enum RRR : int
    {
        Selb = 0x8,
        ShufB = 0xB,
        Mpya = 0xC,
    }
}

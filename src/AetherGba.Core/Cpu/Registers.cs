namespace AetherGba.Core.Cpu;

public sealed class Registers
{
    private ProgramStatusRegister _cpsr = new() { Mode = CpuMode.System, IrqDisable = true };
    public ProgramStatusRegister Cpsr => _cpsr;

    private readonly uint[] _active = new uint[16];
    //fiq mode banks registers 8-12 so index[0] here is r8_fiq and so on
    private readonly uint[] _fiqBankedRegisters = new uint[5];
    private readonly (uint Sp, uint Lr)[] _spLrBanks = new (uint, uint)[4];

    private ProgramStatusRegister _spsrFiq;
    private ProgramStatusRegister _spsrIrq;
    private ProgramStatusRegister _spsrSvc;

    public uint this[int index]
    {
        get => _active[index];
        set => _active[index] = value;
    }

    public uint StackPointer => _active[13];
    public uint LinkRegister => _active[14];

    public uint ProgramCounter
    {
        get => _active[15];
        set => _active[15] = value;
    }

    internal bool Carry { get => _cpsr.Carry; set => _cpsr.Carry = value; }
    internal bool Negative { get => _cpsr.Negative; set => _cpsr.Negative = value; }
    internal bool Overflow { get => _cpsr.Overflow; set => _cpsr.Overflow = value; }
    internal bool Zero { get => _cpsr.Zero; set => _cpsr.Zero = value; }
    internal bool ThumbState { get => _cpsr.ThumbState; set => _cpsr.ThumbState = value; }
    //temp \/
    internal CpuMode Mode { get => _cpsr.Mode; set => _cpsr.Mode = value; }

    private static int GetSpLrBank(CpuMode mode) => mode switch
    {
        CpuMode.Fiq => 1,
        CpuMode.Irq => 2,
        CpuMode.Supervisor => 3,
        _ => 0
    };

    public void SetCpsr(ProgramStatusRegister value)
    {
        CpuMode oldMode = _cpsr.Mode;
        CpuMode newMode = value.Mode;

        if (oldMode != newMode)
        {
            int oldBank = GetSpLrBank(oldMode);
            int newBank = GetSpLrBank(newMode);

            if (oldBank != newBank)
            {
                _spLrBanks[oldBank] = (_active[13], _active[14]);
                (_active[13], _active[14]) = _spLrBanks[newBank];
            }

            if (oldMode == CpuMode.Fiq || newMode == CpuMode.Fiq)
            {
                for (int i = 0; i < _fiqBankedRegisters.Length; i++)
                {
                    (_active[8 + i], _fiqBankedRegisters[i]) = (_fiqBankedRegisters[i], _active[8 + i]);
                }
            }
        }

        _cpsr = value;
    }

    public ProgramStatusRegister GetSpsr() => _cpsr.Mode switch
    {
        CpuMode.Fiq => _spsrFiq,
        CpuMode.Irq => _spsrIrq,
        CpuMode.Supervisor => _spsrSvc,
        _ => throw new InvalidOperationException($"Mode {_cpsr.Mode} has no SPSR")
    };

    public void SetSpsr(CpuMode mode, ProgramStatusRegister value)
    {
        switch (mode)
        {
            case CpuMode.Fiq:
                _spsrFiq = value;
                break;
            case CpuMode.Irq:
                _spsrIrq = value;
                break;
            case CpuMode.Supervisor:
                _spsrSvc = value;
                break;
            default:
                throw new InvalidOperationException($"Mode {mode} has no SPSR");
        }
    }

    public void InitializeForGba()
    {
        _spLrBanks[0] = (0x03007f00, 0);
        _spLrBanks[1] = (0, 0);
        _spLrBanks[2] = (0x03007fa0, 0);
        _spLrBanks[3] = (0x03007fe0, 0);
        (_active[13], _active[14]) = _spLrBanks[GetSpLrBank(_cpsr.Mode)];
    }
}
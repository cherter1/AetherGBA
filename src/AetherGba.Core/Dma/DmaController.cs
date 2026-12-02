using System.Numerics;
using AetherGba.Core.Common;
using AetherGba.Core.Interrupts;
using AetherGba.Core.Memory;

namespace AetherGba.Core.Dma;

public sealed class DmaController
{
    public uint PendImmMask;
    public bool HasPendingImmediate => (PendImmMask & 0b1111) != 0;
    internal readonly DmaChannel[] Channels;
    private readonly InterruptController _interrupts;

    internal DmaController(InterruptController interrupts, GbaMemory memory)
    {
        _interrupts = interrupts;
        Channels = Enumerable.Range(0, 4).Select((_, index) => new DmaChannel(memory, index)).ToArray();
    }

    public void RunDmas(DmaTimingType timingType, GbaBus bus)
    {
        foreach (var channel in Channels)
        {
            if (!channel.Enabled ||
                (DmaTimingType)((channel.Control >> 12) & 0b11) != timingType)
            {
                continue;
            }

            if (timingType is DmaTimingType.VBlank or DmaTimingType.Hblank)
            {
                channel.LengthInternal = channel.Count;
            }

            var index = Array.IndexOf(Channels, channel);
            if (index == 3 && channel.LengthInternal == 0)
            {
                channel.LengthInternal = 0x10000;
            }

            var destIncType = (channel.Control >> 5) & 0b11;
            var sourceIncType = (channel.Control >> 7) & 0b11;
            var repeat = ((channel.Control >> 9) & 1) == 1;
            var is32BitCopy = ((channel.Control >> 10) & 1) == 1;

            var originalLength = channel.LengthInternal;
            var unitSize = is32BitCopy ? 4u : 2u;
            var byteCount = (originalLength << 1) << ((channel.Control >> 10) & 1); //bit 10 - 32bitCopy, length * 2 or 4 depending on that
            var delta = sourceIncType == 0 ? byteCount : (~byteCount + 1);
            /*
             * scenario table
             * d|   0         |   1         |   2            |   3
             * 0| sS,dS       | sS,dE       | sE,dS(singleU) | sS,dS
             * 1| sE,dS       | sE,dE       | sE,dS(singleU) | sE,dS
             * 2| sS,dS(fill) | sS,dE(fill) | sS,dS(singleU) | sS,dS(fill)
             * 3| ILLEGALLLL
             * s
             */
            for (; channel.LengthInternal > 0; channel.LengthInternal--)
            {
                if (is32BitCopy)
                {
                    var value = bus.Read32(channel.SourceInternal);
                    bus.Write32(channel.DestinationInternal, value);
                }
                else
                {
                    var value = bus.Read16(channel.SourceInternal);
                    bus.Write16(channel.DestinationInternal, value);
                }

                switch (sourceIncType)
                {
                    case 0:
                        channel.SourceInternal += unitSize;
                        break;
                    case 1:
                        channel.SourceInternal -= unitSize;
                        break;
                }
                switch (destIncType)
                {
                    case 0:
                        channel.DestinationInternal += unitSize;
                        break;
                    case 1:
                        channel.DestinationInternal -= unitSize;
                        break;
                    case 3:
                        channel.DestinationInternal += unitSize;
                        break;
                }
            }

            if (destIncType == 3)
            {
                channel.LengthInternal = originalLength;
                if (repeat)
                {
                    channel.DestinationInternal = channel.DestinationAddress;
                }
            }

            if ((channel.Control >> 14 & 1) != 1)
            {
                continue;
            }

            _interrupts.Request((InterruptType)((ushort)InterruptType.Dma0 << index));
        }
    }

    public void RunImmediateDma(GbaBus bus)
    {
        while (PendImmMask != 0)
        {
            int idx = BitOperations.TrailingZeroCount(PendImmMask);
            PendImmMask &= ~(1u << idx);
            var channel = Channels[idx];

            if (!channel.Enabled) continue;

            channel.Enabled = false;
            channel.Control = (ushort)BitUtils.SetBit(channel.Control, 15, false);

            if (idx == 3 && channel.LengthInternal == 0)
            {
                channel.LengthInternal = 0x10000;
            }
            var destIncType = (channel.Control >> 5) & 0b11;
            var sourceIncType = (channel.Control >> 7) & 0b11;
            var repeat = ((channel.Control >> 9) & 1) == 1;
            var is32BitCopy = ((channel.Control >> 10) & 1) == 1;

            var originalLength = channel.LengthInternal;
            var unitSize = is32BitCopy ? 4u : 2u;

            for (; channel.LengthInternal > 0; channel.LengthInternal--)
            {
                if (is32BitCopy)
                {
                    var value = bus.Read32(channel.SourceInternal);
                    bus.Write32(channel.DestinationInternal, value);
                }
                else
                {
                    var value = bus.Read16(channel.SourceInternal);
                    bus.Write16(channel.DestinationInternal, value);
                }

                switch (sourceIncType)
                {
                    case 0:
                        channel.SourceInternal += unitSize;
                        break;
                    case 1:
                        channel.SourceInternal -= unitSize;
                        break;
                }
                switch (destIncType)
                {
                    case 0:
                        channel.DestinationInternal += unitSize;
                        break;
                    case 1:
                        channel.DestinationInternal -= unitSize;
                        break;
                    case 3:
                        channel.DestinationInternal += unitSize;
                        break;
                }
            }

            if (destIncType == 3)
            {
                channel.LengthInternal = originalLength;
                if (repeat)
                {
                    channel.DestinationInternal = channel.DestinationAddress;
                }
            }

            if ((channel.Control >> 14 & 1) != 1)
            {
                continue;
            }

            _interrupts.Request((InterruptType)((ushort)InterruptType.Dma0 << idx));
        }
    }
}
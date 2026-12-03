namespace AetherGba.Core.Dma;

public readonly unsafe struct DmaChunkSpan(byte* pointer, int numUnits)
{
    public readonly byte* Pointer = pointer;
    public readonly int NumUnits = numUnits;
}
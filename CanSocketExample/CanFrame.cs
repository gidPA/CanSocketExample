using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct CanFrame
{
    public uint CanId;        // 32-bit CAN_ID + EFF/RTR/ERR flags
    public byte CanDlc;       // Frame payload length in bytes (0..8)
    public byte Pad;          // Padding byte
    public byte Res0;         // Reserved byte 0
    public byte Res1;         // Reserved byte 1
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
    public byte[] Data;       // CAN frame payload (up to 8 bytes)

    public CanFrame(uint id, byte[] data)
    {
        CanId = id;
        CanDlc = (byte)Math.Min(data?.Length ?? 0, 8);
        Pad = 0;
        Res0 = 0;
        Res1 = 0;
        Data = new byte[8];

        if (data != null)
        {
            Array.Copy(data, Data, CanDlc);
        }
    }
}
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Slx.Client.Service;

internal static class LoopbackListenerOwner
{
    // IP Helper MIB_TCPTABLE_OWNER_PID, IPv4 listeners only. Each row has six DWORD fields.
    internal static bool Matches(int port, int processId)
    {
        const int addressFamily = 2, listenerTable = 3, insufficientBuffer = 122;
        int size = 0;
        if (GetExtendedTcpTable(null, ref size, false, addressFamily, listenerTable, 0) != insufficientBuffer
            || size is < 4 or > 4_194_304) return false;
        var buffer = new byte[size];
        if (GetExtendedTcpTable(buffer, ref size, false, addressFamily, listenerTable, 0) != 0) return false;
        var rows = buffer.AsSpan(4, size - 4);
        int count = BinaryPrimitives.ReadInt32LittleEndian(buffer);
        if (count < 0 || count > rows.Length / 24) return false;
        for (int i = 0; i < count; i++)
        {
            var row = rows.Slice(i * 24, 24);
            if (BinaryPrimitives.ReadInt32LittleEndian(row[20..]) == processId
                && BinaryPrimitives.ReadUInt16BigEndian(row[8..]) == port
                && BinaryPrimitives.ReadUInt32BigEndian(row[4..]) == 0x7f000001) return true;
        }
        return false;
    }

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable([Out] byte[]? table, ref int size,
        [MarshalAs(UnmanagedType.Bool)] bool order, int family, int tableClass, int reserved);
}

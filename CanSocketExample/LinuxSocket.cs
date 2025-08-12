using System.Runtime.InteropServices;

public static class LinuxSocket
{
    public const int AF_CAN = 29;
    public const int SOCK_RAW = 3;
    public const int CAN_RAW = 1;
    public const int SOL_CAN_RAW = 101;
    public const int CAN_RAW_FILTER = 1;

    [StructLayout(LayoutKind.Sequential)]
    public struct SockAddrCan
    {
        public ushort CanFamily;
        public int CanIfindex;
        public uint RxId;
        public uint TxId;
    }

    [DllImport("libc", SetLastError = true)]
    public static extern int socket(int domain, int type, int protocol);

    [DllImport("libc", SetLastError = true)]
    public static extern int bind(int sockfd, ref SockAddrCan addr, int addrlen);

    [DllImport("libc", SetLastError = true)]
    public static extern int close(int fd);

    [DllImport("libc", SetLastError = true)]
    public static extern long send(int sockfd, IntPtr buf, long len, int flags);

    [DllImport("libc", SetLastError = true)]
    public static extern long recv(int sockfd, IntPtr buf, long len, int flags);

    [DllImport("libc", SetLastError = true, CharSet = CharSet.Ansi)]
    public static extern uint if_nametoindex(string ifname);

    [DllImport("libc", SetLastError = true)]
    public static extern int setsockopt(int sockfd, int level, int optname,
        IntPtr optval, uint optlen);
}
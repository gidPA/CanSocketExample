using System.Runtime.InteropServices;

public class CanInterface : IDisposable
{
    private int _socket = -1;
    private string _interfaceName;
    private bool _disposed = false;
    private CancellationTokenSource _cancellationTokenSource;

    public CanInterface(string interfaceName)
    {
        _interfaceName = interfaceName;
        _cancellationTokenSource = new CancellationTokenSource();
    }

    public bool Connect()
    {
        try
        {
            // Create CAN socket
            _socket = LinuxSocket.socket(LinuxSocket.AF_CAN, LinuxSocket.SOCK_RAW, LinuxSocket.CAN_RAW);
            if (_socket < 0)
            {
                Console.WriteLine($"Failed to create socket: {Marshal.GetLastWin32Error()}");
                return false;
            }

            // Get interface index
            uint ifindex = LinuxSocket.if_nametoindex(_interfaceName);
            if (ifindex == 0)
            {
                Console.WriteLine($"Interface {_interfaceName} not found");
                LinuxSocket.close(_socket);
                return false;
            }

            // Bind to CAN interface
            var addr = new LinuxSocket.SockAddrCan
            {
                CanFamily = LinuxSocket.AF_CAN,
                CanIfindex = (int)ifindex
            };

            int result = LinuxSocket.bind(_socket, ref addr, Marshal.SizeOf(addr));
            if (result < 0)
            {
                Console.WriteLine($"Failed to bind to interface: {Marshal.GetLastWin32Error()}");
                LinuxSocket.close(_socket);
                return false;
            }

            Console.WriteLine($"Successfully connected to {_interfaceName}");
            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error connecting: {ex.Message}");
            return false;
        }
    }

    public bool SendFrame(uint canId, byte[] data)
    {
        if (_socket < 0)
        {
            Console.WriteLine("Not connected to CAN interface");
            return false;
        }

        try
        {
            var frame = new CanFrame(canId, data);
            int frameSize = Marshal.SizeOf(frame);

            Console.WriteLine($"Sending frame - Size: {frameSize} bytes, ID: 0x{canId:X3}, DLC: {frame.CanDlc}");

            // Allocate unmanaged memory for the frame
            IntPtr framePtr = Marshal.AllocHGlobal(frameSize);

            try
            {
                // Copy the frame structure to unmanaged memory
                Marshal.StructureToPtr(frame, framePtr, false);

                // Send the frame
                long result = LinuxSocket.send(_socket, framePtr, frameSize, 0);

                if (result != frameSize)
                {
                    Console.WriteLine($"Failed to send frame: {Marshal.GetLastWin32Error()}, sent {result}/{frameSize} bytes");
                    return false;
                }

                Console.WriteLine($"Sent CAN frame - ID: 0x{canId:X3}, " +
                    $"Data: {BitConverter.ToString(data ?? new byte[0])}");
                return true;
            }
            finally
            {
                // Free the allocated memory
                Marshal.FreeHGlobal(framePtr);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sending frame: {ex.Message}");
            return false;
        }
    }

    public async Task StartReceiving()
    {
        if (_socket < 0)
        {
            Console.WriteLine("Not connected to CAN interface");
            return;
        }

        await Task.Run(() =>
        {
            Console.WriteLine("Started receiving CAN frames...");

            while (!_cancellationTokenSource.Token.IsCancellationRequested)
            {
                try
                {
                    int frameSize = Marshal.SizeOf<CanFrame>();
                    IntPtr framePtr = Marshal.AllocHGlobal(frameSize);

                    try
                    {
                        long result = LinuxSocket.recv(_socket, framePtr, frameSize, 0);

                        if (result > 0)
                        {
                            var frame = Marshal.PtrToStructure<CanFrame>(framePtr);
                            byte[] frameData = new byte[frame.CanDlc];
                            Array.Copy(frame.Data, frameData, frame.CanDlc);

                            Console.WriteLine($"Received CAN frame - ID: 0x{frame.CanId:X3}, " +
                                $"DLC: {frame.CanDlc}, Data: {BitConverter.ToString(frameData)}");
                        }
                        else if (result < 0)
                        {
                            int error = Marshal.GetLastWin32Error();
                            if (error != 4) // EINTR
                            {
                                Console.WriteLine($"Receive error: {error}");
                                break;
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(framePtr);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error receiving frame: {ex.Message}");
                    break;
                }
            }
        });
    }

    public void StopReceiving()
    {
        _cancellationTokenSource?.Cancel();

        // Close the socket to interrupt any blocking recv calls
        if (_socket >= 0)
        {
            LinuxSocket.close(_socket);
            _socket = -1;
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            StopReceiving();

            // Socket is already closed in StopReceiving, just reset the field
            _socket = -1;

            _cancellationTokenSource?.Dispose();
            _disposed = true;
            Console.WriteLine("CAN interface connection closed");
        }
    }
}

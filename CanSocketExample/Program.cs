class Program
{
    static async Task Main(string[] args)
    {
        const string vcanInterface = "vcan0";

        Console.WriteLine("CAN VCAN Interface Example");
        Console.WriteLine("==========================");
        Console.WriteLine($"Connecting to {vcanInterface}...");

        using (var canInterface = new CanInterface(vcanInterface))
        {
            if (!canInterface.Connect())
            {
                Console.WriteLine("Failed to connect to CAN interface");
                Console.WriteLine("\nTo setup VCAN interface, run:");
                Console.WriteLine("sudo modprobe vcan");
                Console.WriteLine("sudo ip link add dev vcan0 type vcan");
                Console.WriteLine("sudo ip link set up vcan0");
                return;
            }

            // Start receiving in background
            var receiveTask = canInterface.StartReceiving();

            Console.WriteLine("\nPress 's' to send test frames, 'q' to quit");
            Console.WriteLine("Commands: s = send frames, q = quit\n");

            bool running = true;
            uint frameCounter = 0;

            while (running)
            {
                // Non-blocking key check
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true);

                    switch (key.KeyChar)
                    {
                        case 's':
                        case 'S':
                            // Send test frames with different IDs and data
                            await SendTestFrames(canInterface, ++frameCounter);
                            break;

                        case 'q':
                        case 'Q':
                            Console.WriteLine("Quitting...");
                            running = false;
                            canInterface.StopReceiving();
                            break;

                        default:
                            Console.WriteLine("Press 's' to send, 'q' to quit");
                            break;
                    }
                }

                // Small delay to prevent busy waiting
                await Task.Delay(100);
            }

            canInterface.StopReceiving();

            // Wait for the receiving task to complete with a timeout
            try
            {
                await Task.WhenAny(receiveTask, Task.Delay(2000));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error during shutdown: {ex.Message}");
            }
        }
    }

    static async Task SendTestFrames(CanInterface canInterface, uint counter)
    {
        // Send various test frames
        var testFrames = new[]
        {
                new { Id = 0x123U, Data = new byte[] { 0x01, 0x02, 0x03, 0x04 } },
                new { Id = 0x456U, Data = new byte[] { (byte)(counter & 0xFF), 0xAB, 0xCD } },
                new { Id = 0x789U, Data = new byte[] { 0xFF, 0xEE, 0xDD, 0xCC, 0xBB, 0xAA, 0x99, 0x88 } }
            };

        Console.WriteLine($"\nSending test frames (batch #{counter}):");

        foreach (var frame in testFrames)
        {
            canInterface.SendFrame(frame.Id, frame.Data);
            await Task.Delay(100); // Small delay between frames
        }
    }
}
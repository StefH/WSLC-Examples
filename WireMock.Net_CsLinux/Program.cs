using System.Net;
using System.Runtime.Loader;
using CsLinux;
using CsLinux.Oci;

const string imageName = "sheyenrath/wiremock.net-alpine:latest";

var cancellation = new CancellationTokenSource();
var cancellationLock = new object();
var cancellationDisposed = false;

void RequestStop()
{
    lock (cancellationLock)
    {
        if (!cancellationDisposed)
        {
            cancellation.Cancel();
        }
    }
}

void CancelKeyPress(object? _, ConsoleCancelEventArgs e)
{
    e.Cancel = true;
    RequestStop();
}

void Unloading(AssemblyLoadContext _) => RequestStop();

Console.CancelKeyPress += CancelKeyPress;
AssemblyLoadContext.Default.Unloading += Unloading;

try
{
    if (string.IsNullOrEmpty(OciImage.FindReference(imageName)))
    {
        Console.WriteLine($"Pulling '{imageName}' (the first pull may take a few seconds to minutes)...");
        Console.WriteLine(@"The image is stored in `%localappdata%\cs-linux\images`");
    }
    using var image = await OciImage.PullAsync(imageName, cancellationToken: cancellation.Token);

    var machine = new Machine(new MachineConfig
    {
        Image = image,
        MemoryBytes = 1024UL * 1024 * 1024
    });

    var machineTask = machine.RunAsync();

    try
    {
        await using var process = await machine.StartProcessAsync(machine.EntrypointCommand());
        await using var publishedPort = machine.Publish(new IPEndPoint(IPAddress.Loopback, 9091), "127.0.0.1:80");

        var standardOutput = process.Stdout.CopyToAsync(Console.OpenStandardOutput());
        var standardError = process.Stderr.CopyToAsync(Console.OpenStandardError());
        var cancellationTask = Task.Delay(Timeout.Infinite, cancellation.Token);

        Console.Error.WriteLine($"WireMock.Net is running at http://{publishedPort.LocalEndPoint}/");
        Console.Error.WriteLine("Press Ctrl+C to stop.");

        var completed = await Task.WhenAny(process.Exited, machineTask, cancellationTask);
        if (completed == machineTask)
        {
            await machineTask;
        }

        if (!process.Exited.IsCompleted)
        {
            process.Signal("TERM");
        }

        await process.Exited;
        await Task.WhenAll(standardOutput, standardError);
    }
    finally
    {
        machine.Dispose();
    }

    await machineTask;
}
finally
{
    Console.CancelKeyPress -= CancelKeyPress;
    AssemblyLoadContext.Default.Unloading -= Unloading;

    lock (cancellationLock)
    {
        cancellationDisposed = true;
        cancellation.Dispose();
    }
}
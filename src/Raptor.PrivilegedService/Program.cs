using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

if (args.Length > 0 && args[0].Equals("--install", StringComparison.OrdinalIgnoreCase))
{
    try { ServiceInstaller.Install(); }
    catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }
    return;
}
if (args.Length > 0 && args[0].Equals("--uninstall", StringComparison.OrdinalIgnoreCase))
{
    try { ServiceInstaller.Uninstall(); }
    catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }
    return;
}

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options => options.ServiceName = "Raptor Privileged Service");
builder.Services.AddHostedService<PrivilegedPipeWorker>();
await builder.Build().RunAsync();

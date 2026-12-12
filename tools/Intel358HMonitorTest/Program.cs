using System.Globalization;
using System.Security.Principal;
using System.Text;
using LibreHardwareMonitor.Hardware;

int sampleCount = args.Length > 0 ? int.Parse(args[0], CultureInfo.InvariantCulture) : 20;
string outputPath = args.Length > 1 ? Path.GetFullPath(args[1]) : Path.Combine(AppContext.BaseDirectory, "samples.csv");
if (sampleCount < 1)
    throw new ArgumentOutOfRangeException(nameof(sampleCount));

using WindowsIdentity identity = WindowsIdentity.GetCurrent();
Console.WriteLine($"Administrator={new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)}");
Console.WriteLine($"Library={typeof(Computer).Assembly.FullName}");
Console.WriteLine($"Output={outputPath}");
Computer computer = new Computer
{
    IsCpuEnabled = true,
    IsGpuEnabled = true,
    IsBatteryEnabled = true,
    IsMemoryEnabled = true,
    IsStorageEnabled = true,
    IsNetworkEnabled = true
};
try
{
    computer.Open();
    using StreamWriter output = new StreamWriter(outputPath, false, new UTF8Encoding(false));
    output.WriteLine("Timestamp,HardwareType,HardwareName,Identifier,SensorType,SensorName,Value");
    for (int sample = 0; sample < sampleCount; sample++)
    {
        foreach (IHardware hardware in computer.Hardware)
            SampleHardware(hardware, output, sample == 0);
        output.Flush();
        Console.WriteLine($"Sample {sample + 1}/{sampleCount} {DateTimeOffset.Now:O}");
        if (sample + 1 < sampleCount)
            Thread.Sleep(3000);
    }
    File.WriteAllText(Path.ChangeExtension(outputPath, ".report.txt"), computer.GetReport(), Encoding.UTF8);
}
finally
{
    computer.Close();
}

static void SampleHardware(IHardware hardware, StreamWriter output, bool print)
{
    hardware.Update();
    foreach (ISensor sensor in hardware.Sensors)
    {
        string value = sensor.Value?.ToString("R", CultureInfo.InvariantCulture) ?? string.Empty;
        output.WriteLine(string.Join(",", new[]
        {
            DateTimeOffset.Now.ToString("O"), hardware.HardwareType.ToString(), hardware.Name,
            sensor.Identifier.ToString(), sensor.SensorType.ToString(), sensor.Name, value
        }.Select(Csv)));
        if (print)
            Console.WriteLine($"{hardware.HardwareType} {hardware.Name} | {sensor.Identifier} | {sensor.SensorType} | {sensor.Name} = {value}");
    }
    foreach (IHardware child in hardware.SubHardware)
        SampleHardware(child, output, print);
}

static string Csv(string value)
{
    return $"\"{value.Replace("\"", "\"\"")}\"";
}

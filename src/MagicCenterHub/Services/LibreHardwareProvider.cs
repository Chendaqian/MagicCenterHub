using LibreHardwareMonitor.Hardware;
using MagicCenterHub.Models;
using System.Diagnostics;

namespace MagicCenterHub.Services;

/// <summary>
/// 从 LibreHardwareMonitor 读取本轮有效的传感器值。
/// </summary>
internal sealed class LibreHardwareProvider : IDisposable
{
    private const double BytesPerGiB = 1024d * 1024 * 1024;
    private readonly Computer _computer = new();

    public LibreHardwareProvider()
    {
        _computer.Open();
        Enable(() => _computer.IsCpuEnabled = true);
        Enable(() => _computer.IsGpuEnabled = true);
        Enable(() => _computer.IsMemoryEnabled = true);
        Enable(() => _computer.IsBatteryEnabled = true);
        Enable(() => _computer.IsStorageEnabled = true);
        Enable(() => _computer.IsNetworkEnabled = true);
    }

    private static void Enable(Action enable)
    {
        try
        {
            enable();
        }
        catch (Exception error)
        {
            Trace.TraceWarning($"硬件初始化失败：{error.Message}");
        }
    }

    public HardwareData Read()
    {
        HardwareData data = new();
        IList<IHardware> devices = _computer.Hardware;
        IHardware? gpu = devices.FirstOrDefault(device => device.Identifier.ToString().StartsWith("/gpu-intel-integrated/", StringComparison.Ordinal))
            ?? devices.FirstOrDefault(device => device.HardwareType is HardwareType.GpuIntel or HardwareType.GpuNvidia or HardwareType.GpuAmd);

        foreach (IHardware device in devices)
        {
            if (device.HardwareType == HardwareType.Memory && device.Identifier.ToString() != "/ram")
                continue;
            if (device != gpu && device.HardwareType is (HardwareType.GpuIntel or HardwareType.GpuNvidia or HardwareType.GpuAmd))
                continue;

            try
            {
                device.Update();
                ReadSensors(device.HardwareType, device.Sensors, data);
            }
            catch (Exception error)
            {
                Trace.TraceWarning($"读取 {device.Name} 失败：{error.Message}");
            }
        }

        return data;
    }

    private static void ReadSensors(HardwareType type, ISensor[] sensors, HardwareData data)
    {
        // 悬浮窗只读取当前值，每轮也检查新出现的传感器。
        foreach (ISensor sensor in sensors)
        {
            if (sensor.ValuesTimeWindow != TimeSpan.Zero)
                sensor.ValuesTimeWindow = TimeSpan.Zero;
        }

        double? Value(SensorType kind, string name)
        {
            float? value = sensors.FirstOrDefault(sensor => sensor.SensorType == kind && sensor.Name == name)?.Value;

            return value is float number && float.IsFinite(number) ? number : null;
        }

        switch (type)
        {
            case HardwareType.Cpu:
                if (Value(SensorType.Load, "CPU Total") is double usage)
                {
                    data.CpuUsage = Math.Clamp(usage, 0, 100);
                    data.CpuUsageValid = true;
                }
                if ((Value(SensorType.Temperature, "CPU Package") ?? Value(SensorType.Temperature, "Core (Tctl/Tdie)")) is double cpuTemp)
                {
                    data.CpuTemp = cpuTemp;
                    data.CpuTempValid = true;
                }
                foreach (ISensor sensor in sensors)
                {
                    if (sensor.SensorType == SensorType.Clock && sensor.Name.Contains("Core #", StringComparison.Ordinal)
                        && sensor.Value is float frequency && float.IsFinite(frequency))
                        data.CpuFreqMHz = Math.Max(data.CpuFreqMHz, frequency);
                }
                data.CpuFreqValid = data.CpuFreqMHz > 0;
                break;

            case HardwareType.GpuIntel:
            case HardwareType.GpuAmd:
            case HardwareType.GpuNvidia:
                foreach (ISensor sensor in sensors)
                {
                    if (sensor.SensorType != SensorType.Load || sensor.Value is not float load || !float.IsFinite(load))
                        continue;
                    if (sensor.Name != "GPU Core" && !sensor.Name.StartsWith("D3D ", StringComparison.Ordinal))
                        continue;

                    data.GpuUsage = Math.Max(data.GpuUsage, Math.Clamp(load, 0, 100));
                    data.GpuUsageValid = true;
                }
                if (Value(SensorType.Temperature, "GPU Core") is double gpuTemp)
                {
                    data.GpuTemp = gpuTemp;
                    data.GpuTempValid = true;
                }
                if (Value(SensorType.Clock, "GPU Core") is double clock && clock > 0)
                {
                    data.GpuFreqMHz = clock;
                    data.GpuFreqValid = true;
                }
                break;

            case HardwareType.Memory:
                if (Value(SensorType.Data, "Memory Used") is double used &&
                    Value(SensorType.Data, "Memory Available") is double available && used + available > 0)
                {
                    data.MemoryUsedGB = used / BytesPerGiB;
                    data.MemoryTotalGB = (used + available) / BytesPerGiB;
                    data.MemoryValid = true;
                }
                break;

            case HardwareType.Battery:
                if (sensors.FirstOrDefault(sensor => sensor.SensorType == SensorType.Power && sensor.Index == 0)?.Value is float watts && float.IsFinite(watts))
                {
                    data.BatteryWatt += Math.Abs(watts);
                    data.BatteryValid = true;
                }
                break;

            case HardwareType.Storage:
                if (Value(SensorType.Throughput, "Read Rate") is double read && read >= 0 &&
                    Value(SensorType.Throughput, "Write Rate") is double write && write >= 0)
                {
                    data.DiskReadBps += read;
                    data.DiskWriteBps += write;
                    data.DiskValid = true;
                }
                break;

            case HardwareType.Network:
                if (Value(SensorType.Throughput, "Upload Speed") is double up && up >= 0 &&
                    Value(SensorType.Throughput, "Download Speed") is double down && down >= 0)
                {
                    data.NetUpBps = Math.Max(data.NetUpBps, up);
                    data.NetDownBps = Math.Max(data.NetDownBps, down);
                    data.NetValid = true;
                }
                break;
        }
    }

    public void Dispose() => _computer.Close();
}
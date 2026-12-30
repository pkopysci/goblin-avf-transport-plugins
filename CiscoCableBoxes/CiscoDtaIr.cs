using System.Reflection;
using goblin_tools.IrComs;
using goblin_tools.Logging;
using goblin_tools.Logging.LoggingTypes;
using GoblinHardware.BaseDevice;
using GoblinHardware.Communication;
using GoblinHardware.TransportDevices;
using Directory = Crestron.SimplSharp.CrestronIO.Directory;
using FileAccess = Crestron.SimplSharp.CrestronIO.FileAccess;
using FileMode = Crestron.SimplSharp.CrestronIO.FileMode;
using FileStream = Crestron.SimplSharp.CrestronIO.FileStream;
using Path = Crestron.SimplSharp.CrestronIO.Path;

namespace CiscoCableBoxes;

public class CiscoDtaIr : BaseDevice,
ITransportDevice,
IIrDevice,
IChannelTransports,
IDigitalCableTransports
{
    private const string DriverName = "Cisco dta.ir";
    private const int PulseTime = 5;
    private IIrPort? _port;

    public bool SupportsColorButtons { get; } = false;

    public bool SupportsDiscretePower { get; } = false;

    public override void Connect()
    {
        IsOnline = true;
        NotifyOnlineStatus();
    }

    public override void Disconnect()
    {
        IsOnline = false;
        NotifyOnlineStatus();
    }

    public void Initialize(string id, string label)
    {
        Logger.Debug(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Ctv,
            id,
            $"{nameof(Initialize)}({id}, {label})"
        );

        IsInitialized = false;
        if (_port == null)
        {
            Logger.Error(
                LogServiceTypes.Hardware,
                LogDeviceTypes.Ctv,
                id,
                "Ir port not set. Call SetIrPort() first.");
            return;
        }

        Id = id;
        Label = label;
        LoadIrFile();
        IsInitialized = true;
        IsOnline = true;
        NotifyOnlineStatus();
    }

    public void SetIrPort(IIrPort port)
    {
        _port = port;
        if (!_port.IsRegistered)
        {
            _port.Register();
        }
    }

    public void Back()
    {
        if (!CheckInit(nameof(Back))) return;
        Exit();
    }

    public void Exit()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("exit", PulseTime);
    }

    public void Guide()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("guide", PulseTime);
    }

    public void Info()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("info", PulseTime);
    }

    public void NavDown()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("down", PulseTime);
    }

    public void NavLeft()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("left", PulseTime);
    }

    public void NavRight()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("right", PulseTime);
    }

    public void NavUp()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("up", PulseTime);
    }

    public void PowerOff()
    {
        if (!CheckInit(nameof(PowerOff))) return;
        Logger.Warn(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Ctv,
            Id,
            $"{nameof(PowerOff)}() - Action not supported on this device."
        );
    }

    public void PowerOn()
    {
        if (!CheckInit(nameof(PowerOn))) return;
        Logger.Warn(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Ctv,
            Id,
            $"{nameof(PowerOn)}() - Action not supported on this device."
        );
    }

    public void PowerToggle()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        Logger.Warn(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Ctv,
            Id,
            $"{nameof(PowerToggle)}() - Action not supported on this device."
        );
    }

    public void Select()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("select", PulseTime);
    }

    public void Digit(ushort digit)
    {
        if (!CheckInit("Digit")) return;
        _port?.Send(digit.ToString(), PulseTime);
    }

    public void Dash()
    {
        if (!CheckInit(nameof(Dash))) return;
        Logger.Warn(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Ctv,
            Id,
            $"{nameof(Dash)}() - Action not supported on this device."
        );
    }

    public void ChannelUp()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("ch_+", PulseTime);
    }

    public void ChannelDown()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("ch_-", PulseTime);
    }

    public void Menu()
    {
        if (!CheckInit(nameof(Menu))) return;
        Guide();
    }

    public void PageUp()
    {
        if (!CheckInit(nameof(PageUp))) return;
        ChannelUp();
    }

    public void PageDown()
    {
        if (!CheckInit(nameof(PageDown))) return;
        ChannelDown();
    }

    private bool TryCreateDriverFromResource()
    {
        try
        {
            // Get the assembly containing the embedded resource
            var assembly = Assembly.GetExecutingAssembly();

            // Read the embedded resource stream
            const string resourceName = $"{nameof(CiscoCableBoxes)}.{DriverName}";
            using var resourceStream = assembly.GetManifestResourceStream(resourceName);
            if (resourceStream == null)
            {
                throw new Exception("Embedded resource not found.");
            }

            // Create the output file in the executing directory
            var outputFile = Path.Combine(
                Directory.GetApplicationDirectory(),
                Path.Combine(Directory.GetApplicationDirectory(), DriverName));

            using var fileStream = new FileStream(outputFile, FileMode.Create, FileAccess.Write);
            // Copy the contents from the resource stream to the file stream
            var buffer = new byte[1024];
            int bytesRead;
            while ((bytesRead = resourceStream.Read(buffer, 0, buffer.Length)) > 0)
            {
                fileStream.Write(buffer, 0, bytesRead);
            }

            return true;
        }
        catch (Exception e)
        {
            Logger.Error(
                LogServiceTypes.Hardware,
                LogDeviceTypes.Ctv,
                Id,
                $"{nameof(TryCreateDriverFromResource)}() - {e.Message}.");

            return false;
        }
    }

    private void LoadIrFile()
    {
        if (!TryCreateDriverFromResource()) return;
        var driver = Path.Combine(Directory.GetApplicationDirectory(), DriverName);
        Logger.Debug(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Ctv,
            Id,
            $"LoadIrFile() - Loading file {driver}...");

        if (string.IsNullOrEmpty(driver))
        {
            Logger.Error(
                LogServiceTypes.Hardware,
                LogDeviceTypes.Ctv,
                Id,
                $"{nameof(LoadIrFile)}() - Cannot find driver resource {DriverName}.");

            return;
        }

        _port?.LoadIrDriver(driver);
    }

    private bool CheckInit(string methodName)
    {
        if (IsInitialized) return true;
        Logger.Error(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Ctv,
            Id,
            $"{methodName}() - Device  not initialized.");
        return false;
    }
}

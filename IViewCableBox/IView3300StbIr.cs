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

namespace IViewCableBox;

// ReSharper disable once InconsistentNaming
public class IView3300StbIr : BaseDevice, ITransportDevice, IIrDevice, IChannelTransports
{
    private const string DriverName = "iview-3300STB.ir";
    private const int PulseTime = 5;
    private IIrPort? _port;

    public IView3300StbIr()
    {
        Manufacturer = "iView";
        Model = "3300STB";
    }
    
    public bool SupportsColorButtons => false;
    public bool SupportsDiscretePower => false;

    public void SetIrPort(IIrPort port)
    {
        _port = port;
        if (!_port.IsRegistered)
        {
            _port.Register();
        }
    }
    
    public void Initialize(string id, string label)
    {
        Logger.Debug(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Ctv,
            id,
            "Initialize()");
        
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

    public void PowerOn()
    {
    }

    public void PowerOff()
    {
    }

    public void PowerToggle()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("Power", PulseTime);
    }
    
    public void Guide()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("SCHD", PulseTime);
    }

    public void Info()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("Info", PulseTime);
    }

    public void Exit()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("Exit", PulseTime);
    }

    public void Back()
    {
        if (!CheckInit(nameof(Back))) return;
        _port?.Send("Return", PulseTime);
    }

    public void NavUp()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("Up_Arrow", PulseTime);
    }

    public void NavDown()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("Down_Arrow", PulseTime);
    }

    public void NavLeft()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("Left_Arrow", PulseTime);
    }

    public void NavRight()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("Right_Arrow", PulseTime);
    }

    public void Select()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("Select", PulseTime);
    }

    public void Digit(ushort digit)
    {
        if (!CheckInit("Digit")) return;
        _port?.Send(digit.ToString(), PulseTime);
    }

    public void Dash()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("-", PulseTime);
    }

    public void ChannelUp()
    {
        NavUp();
    }

    public void ChannelDown()
    {
        NavDown();
    }

    public void ToggleClosedCaptioning()
    {
        if (!CheckInit(nameof(PowerToggle))) return;
        _port?.Send("CC", PulseTime);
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
                $"LoadIrFile() - Cannot find driver resource {DriverName}.");
				
            return;
        }

        _port?.LoadIrDriver(driver);
    }
    
    private bool TryCreateDriverFromResource()
    {
        try
        {
            // Get the assembly containing the embedded resource
            var assembly = Assembly.GetExecutingAssembly();

            // Read the embedded resource stream
            const string resourceName = $"IViewCableBox.{DriverName}";
            using var resourceStream = assembly.GetManifestResourceStream(resourceName);
            if (resourceStream == null)
            {
                throw new Exception("Embedded resource not found.");
            }

            // Create the output file in the executing directory
            var outputFile = Path.Combine(
                Directory.GetApplicationDirectory(),
                Path.Combine(Directory.GetApplicationDirectory(),DriverName));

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
                $"TryCreateDriverFromResource() - {e.Message}.");
				
            return false;
        }
    }
}
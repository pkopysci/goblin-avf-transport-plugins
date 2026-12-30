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

namespace DirecTvCableBox;

/// <summary>
/// Transport device implementation for controlling a DirecTV H25 cable box using IR.
/// </summary>
public class DirecTvCableBoxIr : BaseDevice,
ITransportDevice,
IIrDevice,
IChannelTransports,
IColorButtonTransports,
IDigitalCableTransports
{
	private const string DriverName = "CableBox_DirecTV_H25-100.ir";
	private const int PulseTime = 150;
	private IIrPort? _port;

	/// <summary>
	/// Instantiates a new instance of <see cref="DirecTvCableBoxIr"/>.
	/// </summary>
	public DirecTvCableBoxIr()
	{
		SupportsColorButtons = true;
		SupportsDiscretePower = true;
		Model = "H25-100";
		Manufacturer = "DirecTV";
	}

	/// <inheritdoc />
	public bool SupportsColorButtons { get; }

	/// <inheritdoc />
	public bool SupportsDiscretePower { get; }
	

	public void SetIrPort(IIrPort port)
	{
		_port = port;
		if (!_port.IsRegistered)
		{
				_port.Register();
		}
	}

	/// <inheritdoc />
	public void Initialize(string id, string label)
	{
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
		
		// TODO: register port if it has not already been registered

		Id = id;
		Label = label;
		LoadIrFile();
		IsInitialized = true;
		IsOnline = true;
		
		Logger.Debug(
			LogServiceTypes.Hardware,
			LogDeviceTypes.Ctv,
			id,
			"Initialize()");
		
		NotifyOnlineStatus();
	}

	/// <inheritdoc />
	public override void Connect()
	{
	}

	/// <inheritdoc />
	public override void Disconnect() { }

	/// <inheritdoc />
	public void Back()
	{
		if (CheckInit("Back"))
		{
			_port?.Send("BACK", PulseTime);
		}
	}

	/// <inheritdoc />
	public void Blue()
	{
		if (CheckInit("Blue"))
		{
			_port?.Send("BLUE", PulseTime);
		}
	}

	/// <inheritdoc />
	public void ChannelDown()
	{
		if (CheckInit("ChannelDown"))
		{
			_port?.Send("CH-", PulseTime);
		}
	}

	/// <inheritdoc />
	public void ChannelUp()
	{
		if (CheckInit("ChannelUp"))
		{
			_port?.Send("CH+", PulseTime);
		}
	}

	/// <inheritdoc />
	public void Dash()
	{
		if (CheckInit("Dash"))
		{
			_port?.Send("DIGIT_-", PulseTime);
		}
	}

	/// <inheritdoc />
	public void Digit(ushort digit)
	{
		if (!CheckInit("Digit"))
		{
			return;
		}

		_port?.Send(digit.ToString(), PulseTime);
	}

	/// <inheritdoc />
	public void Exit()
	{
		if (CheckInit("Exit"))
		{
			_port?.Send("EXIT", PulseTime);
		}
	}

	/// <inheritdoc />
	public void Green()
	{
		if (CheckInit("Green"))
		{
			_port?.Send("GREEN", PulseTime);
		}
	}

	/// <inheritdoc />
	public void Guide()
	{
		if (CheckInit("Guide"))
		{
			_port?.Send("GUIDE", PulseTime);
		}
	}

	/// <inheritdoc />
	public void Info()
	{
		if (CheckInit("Info"))
		{
			_port?.Send("INFO", PulseTime);
		}
	}

	/// <inheritdoc />
	public void Menu()
	{
		if (CheckInit("Menu"))
		{
			_port?.Send("MENU", PulseTime);
		}
	}

	/// <inheritdoc />
	public void NavDown()
	{
		if (CheckInit("NavDown"))
		{
			_port?.Send("DN_ARROW", PulseTime);
		}
	}

	/// <inheritdoc />
	public void NavLeft()
	{
		if (CheckInit("NavLeft"))
		{
			_port?.Send("LEFT_ARROW", PulseTime);
		}
	}

	/// <inheritdoc />
	public void NavRight()
	{
		if (CheckInit("NavRight"))
		{
			_port?.Send("RIGHT_ARROW", PulseTime);
		}
	}

	/// <inheritdoc />
	public void NavUp()
	{
		if (CheckInit("NavUp"))
		{
			_port?.Send("UP_ARROW", PulseTime);
		}
	}

	/// <inheritdoc />
	public void PageDown()
	{
		if (CheckInit("PageDown"))
		{
			_port?.Send("PAGE_DOWN", PulseTime);
		}
	}

	/// <inheritdoc />
	public void PageUp()
	{
		if (CheckInit("PageUp"))
		{
			_port?.Send("PAGE_UP", PulseTime);
		}
	}

	/// <inheritdoc />
	public void PowerOff()
	{
		if (CheckInit("PowerOff"))
		{
			_port?.Send("POWER_OFF", PulseTime);
		}
	}

	/// <inheritdoc />
	public void PowerOn()
	{
		if (CheckInit("PowerOn"))
		{
			_port?.Send("POWER_ON", PulseTime);
		}
	}

	/// <inheritdoc />
	public void PowerToggle()
	{
		if (CheckInit("PowerTOggle"))
		{
			Logger.Warn(
				LogServiceTypes.Hardware,
				LogDeviceTypes.Ctv,
				Id,
				"PowerToggle() is not supported by this device.");
		}
	}
	
	/// <inheritdoc />
	public void Red()
	{
		if (CheckInit("Red"))
		{
			_port?.Send("RED", PulseTime);
		}
	}
	
	/// <inheritdoc />
	public void Yellow()
	{
		if (CheckInit("Yellow"))
		{
			_port?.Send("YELLOW", PulseTime);
		}
	}

	/// <inheritdoc />
	public void Select()
	{
		if (CheckInit("Select"))
		{
			_port?.Send("SELECT", PulseTime);
		}
	}

	private void LoadIrFile()
	{
		if (!TryCreateDriverFromResource())
		{
			return;
		}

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

	private bool TryCreateDriverFromResource()
	{
		try
		{
			// Get the assembly containing the embedded resource
			var assembly = Assembly.GetExecutingAssembly();

			// Read the embedded resource stream
			const string resourceName = $"DirecTVCableBox.{DriverName}";
			using var resourceStream = assembly.GetManifestResourceStream(resourceName);
			if (resourceStream == null)
			{
				throw new Exception("Embedded resource not found.");
			}

			// Create the output file in the executing directory
			string outputFile = Path.Combine(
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

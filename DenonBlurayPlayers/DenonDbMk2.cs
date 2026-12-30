using System.Text;
using goblin_tools.GenericEventArgs;
using goblin_tools.Logging;
using goblin_tools.Logging.LoggingTypes;
using goblin_tools.NetComs;
using GoblinHardware.BaseDevice;
using GoblinHardware.Communication;
using GoblinHardware.TransportDevices;

namespace DenonBlurayPlayers;

/// <summary>
/// Denon DB-500 MK2 Blu-ray player plugin, using <see cref="Net8TcpClient"/> (a .NET 8
/// <see cref="System.Net.Sockets.TcpClient"/> wrapper) for the transport instead of the
/// Crestron-specific BasicTcpClient.
/// </summary>
public class DenonDbMk2 : BaseDevice, ITransportDevice, IPlaybackTransports, ITcpDevice, IDisposable, IColorButtonTransports, IDigitalCableTransports
{
    private Net8TcpClient? _client;
    private string _host = string.Empty;
    private int _port = 9030;
    private bool _disposed;

    ~DenonDbMk2()
    {
        Dispose(false);
    }

    public bool SupportsColorButtons => true;
    public bool SupportsDiscretePower => true;
    public bool SupportsEject => true;
    public bool SupportsRecord => false;

    public void SetTcpConnectionInfo(string host, int port)
    {
        if (string.IsNullOrEmpty(host) || port < 1)
        {
            Logger.Error(
                LogServiceTypes.Hardware,
                LogDeviceTypes.Bluray,
                nameof(DenonDbMk2),
                "SetTcpConnectionInfo() - host cannot be null or empty and port must be > 0.");
            return;
        }

        _host = host;
        _port = port;
    }

    public override void Connect()
    {
        if (_client == null || IsOnline) return;

        Logger.Debug(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Bluray,
            Id,
            "Connect()");

        _client.Connect();
    }

    public override void Disconnect()
    {
        if (_client == null || !IsOnline) return;

        Logger.Debug(
            LogServiceTypes.Hardware,
            LogDeviceTypes.Bluray,
            Id,
            "Disconnect()");

        _client.Disconnect();
    }

    public void Initialize(string id, string label)
    {
        IsInitialized = false;
        if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(label))
        {
            Logger.Error(
                LogServiceTypes.Hardware,
                LogDeviceTypes.Bluray,
                nameof(DenonDbMk2),
                "Initialize() - id and label cannot be null or empty.");
            return;
        }

        if (string.IsNullOrEmpty(_host))
        {
            Logger.Error(
                LogServiceTypes.Hardware,
                LogDeviceTypes.Bluray,
                nameof(DenonDbMk2),
                "Initialize() - Call SetTcpConnectionInfo() first.");
            return;
        }

        Id = id;
        Label = label;

        if (_client != null)
        {
            UnsubscribeClient();
            _client.Dispose();
        }

        _client = new Net8TcpClient(_host, _port, 1024)
        {
            EnableReconnect = true
        };
        SubscribeClient();
        IsInitialized = true;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    public void PowerOn()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PW00");
    }

    public void PowerOff()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PW01");
    }

    public void PowerToggle()
    {
    }

    public void PageUp()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PGCPNV");
    }

    public void PageDown()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PGCPNX");
    }

    public void Guide()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0DVPU");
    }

    public void Menu()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0DVTP");
    }

    public void Info()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0DVOP");
    }

    public void Exit()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCHM");
    }

    public void Back()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCRTN");
    }

    public void Play()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCRTN");
    }

    public void Pause()
    {
        if (!_client?.Connected ?? false) return;
        Send("@02348");
    }

    public void Stop()
    {
        if (!_client?.Connected ?? false) return;
        Send("@02354");
    }

    public void Record()
    {
    }

    public void ScanForward()
    {
        if (!_client?.Connected ?? false) return;
        Send("@02332");
    }

    public void ScanReverse()
    {
        if (!_client?.Connected ?? false) return;
        Send("@02333");
    }

    public void SkipForward()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCGPNX");
    }

    public void SkipReverse()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCGPPV");
    }

    public void Eject()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCDTRYOP");
    }

    public void NavUp()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCCUSR3");
    }

    public void NavDown()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCCUSR4");
    }

    public void NavLeft()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCCUSR1");
    }

    public void NavRight()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCCUSR2");
    }

    public void Select()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0PCENTR");
    }

    public void Red()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0DVFCLR1");
    }

    public void Green()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0DVFCLR2");
    }

    public void Yellow()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0DVFCLR4");
    }

    public void Blue()
    {
        if (!_client?.Connected ?? false) return;
        Send("@0DVFCLR3");
    }

    private void Dispose(bool disposing)
    {
        if (_disposed) return;
        if (disposing)
        {
            if (_client != null)
            {
                UnsubscribeClient();
                _client.Dispose();
                _client = null;
            }
        }

        _disposed = true;
    }

    private void ClientStatusChangedHandler(object? sender, EventArgs e)
    {
        IsOnline = _client?.Connected ?? false;
        NotifyOnlineStatus();
    }

    private void ClientConnectFailedHandler(object? sender, GenericSingleEventArgs<Exception> e)
    {
        Logger.Debug(LogServiceTypes.Hardware, LogDeviceTypes.Bluray, Id, $"Connection failed - {e.Arg.Message}");
        IsOnline = _client?.Connected ?? false;
        NotifyOnlineStatus();
    }

    private void ClientConnectedHandler(object? sender, EventArgs e)
    {
        IsOnline = _client?.Connected ?? false;
        NotifyOnlineStatus();
    }

    private void SubscribeClient()
    {
        if (_client == null) return;
        _client.ConnectionFailed += ClientConnectFailedHandler;
        _client.ClientConnected += ClientConnectedHandler;
        _client.StatusChanged += ClientStatusChangedHandler;
        _client.RxBytesReceived += ClientRxHandler;
    }

    private void UnsubscribeClient()
    {
        if (_client == null) return;
        _client.RxBytesReceived -= ClientRxHandler;
        _client.ConnectionFailed -= ClientConnectFailedHandler;
        _client.ClientConnected -= ClientConnectedHandler;
        _client.StatusChanged -= ClientStatusChangedHandler;
    }

    private void ClientRxHandler(object? sender, GenericSingleEventArgs<byte[]> args)
    {
        var rx = Encoding.Latin1.GetString(args.Arg);
        Logger.Debug(LogServiceTypes.Hardware, LogDeviceTypes.Bluray, Id, $"Reponse Received: {rx}");
    }

    private void Send(string tx)
    {
        var cmd = $"{tx}\r";
        Logger.Debug(LogServiceTypes.Hardware, LogDeviceTypes.Bluray, Id, $"Sending: {cmd}");
        _client?.Send(Encoding.Latin1.GetBytes(cmd));
    }
}

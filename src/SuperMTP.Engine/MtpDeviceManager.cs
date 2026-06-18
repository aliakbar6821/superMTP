using System.Runtime.InteropServices;
using PortableDeviceApiLib;
using PortableDeviceTypesLib;
using IPortableDeviceValues =
    PortableDeviceTypesLib.IPortableDeviceValues;

namespace SuperMTP.Engine;

/// <summary>
/// Finds MTP devices connected to Windows using WPD COM API.
/// </summary>
public sealed class MtpDeviceManager : IDisposable
{
    private readonly PortableDeviceManagerClass _mgr;
    private bool _disposed;

    public MtpDeviceManager()
    {
        _mgr = new PortableDeviceManagerClass();
    }

    public List<DeviceInfo> GetConnectedDevices()
    {
        var list = new List<DeviceInfo>();
        _mgr.RefreshDeviceList();

        uint count = 0;
        _mgr.GetDevices(null, ref count);
        if (count == 0) return list;

        var ids = new string[count];
        _mgr.GetDevices(ids, ref count);

        foreach (var id in ids)
        {
            try { list.Add(ReadDeviceInfo(id)); }
            catch { /* skip bad device */ }
        }
        return list;
    }

    private DeviceInfo ReadDeviceInfo(string id)
    {
        string Read(Action<uint> getLen,
                    Action<ushort[], uint> getData)
        {
            uint len = 0;
            getLen(len);
            if (len == 0) return "Unknown";
            var buf = new ushort[len];
            getData(buf, len);
            return new string(buf.Select(c => (char)c).ToArray())
                       .TrimEnd('\0');
        }

        var name = Read(
            l => _mgr.GetDeviceFriendlyName(id, null, ref l),
            (b, l) => _mgr.GetDeviceFriendlyName(id, b, ref l));

        var mfg = Read(
            l => _mgr.GetDeviceManufacturer(id, null, ref l),
            (b, l) => _mgr.GetDeviceManufacturer(id, b, ref l));

        var desc = Read(
            l => _mgr.GetDeviceDescription(id, null, ref l),
            (b, l) => _mgr.GetDeviceDescription(id, b, ref l));

        return new DeviceInfo
        {
            DeviceId     = id,
            FriendlyName = name,
            Manufacturer = mfg,
            Description  = desc
        };
    }

    public MtpTransferSession OpenSession(string deviceId)
    {
        var device = new PortableDeviceClass();

        var clientKey = new _tagpropertykey
        {
            fmtid = new Guid("204D9F0C-2292-4080-9F42-40664E70F859"),
            pid   = 2
        };

        var info = (IPortableDeviceValues)
            new PortableDeviceValuesClass();
        info.SetStringValue(ref clientKey, "SuperMTP");

        device.Open(deviceId, info);
        return new MtpTransferSession(device, deviceId);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            Marshal.ReleaseComObject(_mgr);
        }
    }
}

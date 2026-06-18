using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using PortableDeviceApiLib;
using PortableDeviceTypesLib;
using IPortableDeviceValues =
    PortableDeviceTypesLib.IPortableDeviceValues;

namespace SuperMTP.Engine;

/// <summary>
/// One open MTP session to a device.
/// All transfers go through this one session.
/// Keeping it open prevents Android "device busy" errors.
/// </summary>
public sealed class MtpTransferSession : IDisposable
{
    // WPD property keys
    private static _tagpropertykey Key(Guid g, uint pid) =>
        new() { fmtid = g, pid = pid };

    private static readonly Guid OBJ =
        new("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C");

    private static _tagpropertykey PARENT_ID  => Key(OBJ, 3);
    private static _tagpropertykey SIZE        => Key(OBJ, 11);
    private static _tagpropertykey ORIG_NAME   => Key(OBJ, 12);
    private static _tagpropertykey OBJ_NAME    => Key(OBJ, 4);
    private static _tagpropertykey CONTENT_TYPE => Key(OBJ, 7);
    private static _tagpropertykey FORMAT      => Key(OBJ, 6);

    private static readonly Guid CONTENT_FOLDER =
        new("27E2E392-A111-48E0-AB0C-E17705A05F85");
    private static readonly Guid CONTENT_FILE =
        new("0085E0A6-8D34-45D4-A345-5D212680BD0D");
    private static readonly Guid FORMAT_UNSPECIFIED =
        new("30000000-AE6C-4804-98BA-C57B46965FE7");

    private const string DEVICE_ROOT = "DEVICE";
    private const int    CHUNK       = 512 * 1024; // 512 KB

    private readonly PortableDeviceClass _device;
    private bool _disposed;

    public string DeviceId { get; }

    internal MtpTransferSession(PortableDeviceClass device, string id)
    {
        _device  = device;
        DeviceId = id;
    }

    public string GetDefaultStorageId()
    {
        _device.Content(out IPortableDeviceContent content);
        content.EnumObjects(0, DEVICE_ROOT, null,
            out IEnumPortableDeviceObjectIDs enumerator);

        uint fetched = 0;
        string id;
        enumerator.Next(1, out id, ref fetched);

        Marshal.ReleaseComObject(enumerator);
        Marshal.ReleaseComObject(content);

        if (fetched == 0 || string.IsNullOrEmpty(id))
            throw new InvalidOperationException("No storage on device.");
        return id;
    }

    public string GetOrCreateDestinationFolder(string folderName)
    {
        var storageId = GetDefaultStorageId();
        var existing  = FindChild(storageId, folderName);
        return existing ?? CreateFolder(storageId, folderName);
    }

    public void TransferFile(
        string localPath,
        string destFolderId,
        Action<long, long>? progress = null,
        CancellationToken ct = default)
    {
        if (!File.Exists(localPath))
            throw new FileNotFoundException("File not found.", localPath);

        var fi       = new FileInfo(localPath);
        var fileSize = fi.Length;
        var fileName = fi.Name;

        _device.Content(out IPortableDeviceContent content);

        var props = (IPortableDeviceValues)new PortableDeviceValuesClass();
        var pk_parent  = PARENT_ID;
        var pk_size    = SIZE;
        var pk_orig    = ORIG_NAME;
        var pk_name    = OBJ_NAME;
        var pk_ctype   = CONTENT_TYPE;
        var pk_fmt     = FORMAT;
        var ct_file    = CONTENT_FILE;
        var fmt_unspc  = FORMAT_UNSPECIFIED;

        props.SetStringValue(ref pk_parent, destFolderId);
        props.SetUnsignedLargeIntegerValue(ref pk_size, (ulong)fileSize);
        props.SetStringValue(ref pk_orig, fileName);
        props.SetStringValue(ref pk_name,
            Path.GetFileNameWithoutExtension(fileName));
        props.SetGuidValue(ref pk_ctype, ref ct_file);
        props.SetGuidValue(ref pk_fmt,   ref fmt_unspc);

        uint unused1 = (uint)CHUNK;
        content.CreateObjectWithPropertiesAndData(
            props,
            out IStream stream,
            ref unused1,
            out _);

        long written = 0;
        var  buf     = new byte[CHUNK];

        using (var src = File.OpenRead(localPath))
        {
            int read;
            while ((read = src.Read(buf, 0, CHUNK)) > 0)
            {
                ct.ThrowIfCancellationRequested();
                stream.Write(buf, read, IntPtr.Zero);
                written += read;
                progress?.Invoke(written, fileSize);
            }
        }

        stream.Commit(0);
        Marshal.ReleaseComObject(stream);
        Marshal.ReleaseComObject(props);
        Marshal.ReleaseComObject(content);
    }

    private string? FindChild(string parentId, string name)
    {
        _device.Content(out IPortableDeviceContent content);
        content.EnumObjects(0, parentId, null,
            out IEnumPortableDeviceObjectIDs enumerator);
        content.Properties(out IPortableDeviceProperties props);

        var keyCol = (PortableDeviceTypesLib.IPortableDeviceKeyCollection)
            new PortableDeviceKeyCollectionClass();
        var nameKey = OBJ_NAME;
        keyCol.Add(ref nameKey);

        string? found  = null;
        uint    fetched = 0;
        string  objId;

        do
        {
            enumerator.Next(1, out objId, ref fetched);
            if (fetched == 0) break;
            try
            {
                props.GetValues(objId, keyCol, out IPortableDeviceValues vals);
                var nk = OBJ_NAME;
                vals.GetStringValue(ref nk, out string objName);
                Marshal.ReleaseComObject(vals);
                if (objName.Equals(name, StringComparison.OrdinalIgnoreCase))
                {
                    found = objId;
                    break;
                }
            }
            catch { /* skip */ }
        } while (true);

        Marshal.ReleaseComObject(enumerator);
        Marshal.ReleaseComObject(props);
        Marshal.ReleaseComObject(keyCol);
        Marshal.ReleaseComObject(content);
        return found;
    }

    private string CreateFolder(string parentId, string name)
    {
        _device.Content(out IPortableDeviceContent content);

        var props = (IPortableDeviceValues)new PortableDeviceValuesClass();
        var pk_parent = PARENT_ID;
        var pk_name   = OBJ_NAME;
        var pk_orig   = ORIG_NAME;
        var pk_ctype  = CONTENT_TYPE;
        var ct_folder = CONTENT_FOLDER;

        props.SetStringValue(ref pk_parent, parentId);
        props.SetStringValue(ref pk_name,   name);
        props.SetStringValue(ref pk_orig,   name);
        props.SetGuidValue(ref pk_ctype, ref ct_folder);

        content.CreateObjectWithPropertiesOnly(props, out string newId);

        Marshal.ReleaseComObject(props);
        Marshal.ReleaseComObject(content);
        return newId;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            try { _device.Close(); } catch { }
            Marshal.ReleaseComObject(_device);
        }
    }
}

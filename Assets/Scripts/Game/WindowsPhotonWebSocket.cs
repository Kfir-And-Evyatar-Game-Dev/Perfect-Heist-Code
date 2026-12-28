#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;
using Photon.Client;


/// <summary>
/// Uses the Windows TLS and certificate store for Photon's WSS connection.
/// Photon's built-in socket fails in Unity on Windows: Mono's certificate check throws "Chain instance is empty".
/// </summary>
[UnityEngine.Scripting.Preserve]
public sealed class WindowsPhotonWebSocket : PhotonSocket
{
    const uint SecureRequest = 0x00800000;
    const uint UpgradeToWebSocket = 114;
    const uint StatusCodeQuery = 19, AsNumberFlag = 0x20000000;
    const uint QueryNumericStatus = StatusCodeQuery | AsNumberFlag;
    const uint NamedProxy = 3, AutomaticProxy = 4;
    const uint SwitchingProtocols = 101;      // the HTTP answer to a successful WebSocket upgrade
    const ushort NormalClosure = 1000;        // the WebSocket close status
    const uint BinaryMessage = 0;
    const uint BinaryFragment = 1;
    const uint CloseMessage = 4;
    const int MaximumMessageSize = 1024 * 1024, ReceiveBufferSize = 16 * 1024;
    const int ResolveTimeoutMs = 8000, ConnectTimeoutMs = 10000, SendTimeoutMs = 10000, ReceiveTimeoutMs = 15000;

    readonly object gate = new object();
    HttpHandle socket;
    bool stopped;

    [UnityEngine.Scripting.Preserve]
    public WindowsPhotonWebSocket(PeerBase peer) : base(peer)
    {
        ServerAddress = peer.ServerAddress;
        ProxyServerAddress = peer.ProxyServerAddress;
        PollReceive = false;
    }

    public override bool Connect()
    {
        State = PhotonSocketState.Connecting;
        ThreadPool.QueueUserWorkItem(_ => ConnectAndReceive());
        return true;
    }

    void ConnectAndReceive()
    {
        bool opened = false;
        try
        {
            Uri endpoint = new Uri(ConnectAddress.Replace("//?", "/?"));
            if (endpoint.Scheme != "wss")
                throw new InvalidOperationException("Expected a secure Photon WebSocket.");

            // WinHTTP keeps its normal certificate chain and hostname checks enabled.
            uint proxyMode = string.IsNullOrEmpty(ProxyServerAddress) ? AutomaticProxy : NamedProxy;
            using (HttpHandle session = Valid(WinHttpOpen("Perfect Heist", proxyMode, ProxyServerAddress, null, 0)))
            using (HttpHandle connection = Valid(WinHttpConnect(session, endpoint.IdnHost, (ushort)endpoint.Port, 0)))
            using (HttpHandle request = Valid(WinHttpOpenRequest(connection, "GET", endpoint.PathAndQuery,
                       null, null, IntPtr.Zero, SecureRequest)))
            {
                Require(WinHttpSetTimeouts(request, ResolveTimeoutMs, ConnectTimeoutMs, SendTimeoutMs, ReceiveTimeoutMs));
                Require(WinHttpSetOption(request, UpgradeToWebSocket, IntPtr.Zero, 0));
                string headers = string.IsNullOrEmpty(SerializationProtocol) ? null :
                    "Sec-WebSocket-Protocol: " + SerializationProtocol + "\r\n";
                Require(WinHttpSendRequest(request, headers, headers == null ? 0u : (uint)headers.Length,
                    IntPtr.Zero, 0, 0, IntPtr.Zero));
                Require(WinHttpReceiveResponse(request, IntPtr.Zero));
                uint size = sizeof(uint);
                Require(WinHttpQueryHeaders(request, QueryNumericStatus, null, out uint status, ref size, IntPtr.Zero));
                if (status != SwitchingProtocols) throw new IOException("Photon WebSocket upgrade returned HTTP " + status);

                using (HttpHandle upgraded = Valid(WinHttpWebSocketCompleteUpgrade(request, IntPtr.Zero)))
                {
                    lock (gate)
                    {
                        if (stopped) return;
                        socket = upgraded;
                        State = PhotonSocketState.Connected;
                        opened = true;
                    }
                    ReceiveMessages(upgraded);
                }
            }

            Fail(StatusCode.DisconnectByServerReasonUnknown, null);
        }
        catch (Exception error)
        {
            Fail(opened ? StatusCode.ExceptionOnReceive : StatusCode.ExceptionOnConnect, error.Message);
        }
        finally
        {
            lock (gate) socket = null;
        }
    }

    void ReceiveMessages(HttpHandle connection)
    {
        var buffer = new byte[ReceiveBufferSize];
        using (var message = new MemoryStream())
        {
            while (true)
            {
                lock (gate)
                {
                    if (stopped) return;
                }

                Check(WinHttpWebSocketReceive(connection, buffer, (uint)buffer.Length, out uint bytes, out uint type));
                if (type == CloseMessage) return;
                if (type != BinaryMessage && type != BinaryFragment)
                    throw new IOException("Photon returned a non-binary WebSocket message.");
                if (message.Length + bytes > MaximumMessageSize)
                    throw new IOException("Photon WebSocket message exceeded the receive limit.");

                message.Write(buffer, 0, (int)bytes);
                if (type == BinaryMessage)
                {
                    HandleReceivedDatagram(message.GetBuffer(), (int)message.Length, true);
                    message.SetLength(0);
                }
            }
        }
    }

    public override PhotonSocketError Send(byte[] data, int length)
    {
        uint result;
        lock (gate)
        {
            if (stopped || socket == null || socket.IsClosed) return PhotonSocketError.Skipped;
            result = WinHttpWebSocketSend(socket, BinaryMessage, data, (uint)length);
        }
        if (result == 0) return PhotonSocketError.Success;
        Fail(StatusCode.Exception, new Win32Exception((int)result).Message);
        return PhotonSocketError.Exception;
    }

    public override PhotonSocketError Receive(out byte[] data)
    {
        data = null;
        return PhotonSocketError.NoData;
    }

    public override bool Disconnect()
    {
        lock (gate)
        {
            stopped = true;
            State = PhotonSocketState.Disconnected;
            if (socket != null && !socket.IsClosed)
                WinHttpWebSocketShutdown(socket, NormalClosure, IntPtr.Zero, 0);
        }
        return true;
    }

    void Fail(StatusCode status, string message)
    {
        lock (gate)
        {
            if (stopped) return;
            stopped = true;
            if (message != null) EnqueueDebugReturn(LogLevel.Error, "Photon WinHTTP: " + message);
            HandleException(status);
        }
    }

    static HttpHandle Valid(HttpHandle handle)
    {
        Require(handle != null && !handle.IsInvalid);
        return handle;
    }

    static void Require(bool success)
    {
        if (!success) throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    static void Check(uint result)
    {
        if (result != 0) throw new Win32Exception((int)result);
    }

    sealed class HttpHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public HttpHandle() : base(true) { }
        protected override bool ReleaseHandle() => WinHttpCloseHandle(handle);
    }

    [DllImport("winhttp.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    static extern HttpHandle WinHttpOpen(string agent, uint access, string proxy, string bypass, uint flags);
    [DllImport("winhttp.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    static extern HttpHandle WinHttpConnect(HttpHandle session, string host, ushort port, uint reserved);
    [DllImport("winhttp.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    static extern HttpHandle WinHttpOpenRequest(HttpHandle connection, string verb, string path, string version,
        string referrer, IntPtr acceptTypes, uint flags);
    [DllImport("winhttp.dll", SetLastError = true)]
    static extern bool WinHttpSetTimeouts(HttpHandle handle, int resolve, int connect, int send, int receive);
    [DllImport("winhttp.dll", SetLastError = true)]
    static extern bool WinHttpSetOption(HttpHandle request, uint option, IntPtr value, uint length);
    [DllImport("winhttp.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    static extern bool WinHttpSendRequest(HttpHandle request, string headers, uint headerLength,
        IntPtr data, uint dataLength, uint totalLength, IntPtr context);
    [DllImport("winhttp.dll", SetLastError = true)]
    static extern bool WinHttpReceiveResponse(HttpHandle request, IntPtr reserved);
    [DllImport("winhttp.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    static extern bool WinHttpQueryHeaders(HttpHandle request, uint level, string name,
        out uint value, ref uint length, IntPtr index);
    [DllImport("winhttp.dll", SetLastError = true)]
    static extern HttpHandle WinHttpWebSocketCompleteUpgrade(HttpHandle request, IntPtr context);
    [DllImport("winhttp.dll")]
    static extern uint WinHttpWebSocketSend(HttpHandle socket, uint type, byte[] data, uint length);
    [DllImport("winhttp.dll")]
    static extern uint WinHttpWebSocketReceive(HttpHandle socket, [Out] byte[] data, uint length,
        out uint bytes, out uint type);
    [DllImport("winhttp.dll")]
    static extern uint WinHttpWebSocketShutdown(HttpHandle socket, ushort status, IntPtr reason, uint length);
    [DllImport("winhttp.dll")]
    static extern bool WinHttpCloseHandle(IntPtr handle);
}
#endif

using System;
using System.Net;
using System.Net.Sockets;
using SkeletonStreamer.Skeleton;

namespace SkeletonStreamer.Networking
{
    public sealed class UdpSkeletonSender : IDisposable
    {
        private readonly object _sendLock = new object();
        private readonly IPEndPoint _remoteEndPoint;
        private readonly UdpClient _udpClient;
        private readonly Action<string> _logError;
        private bool _disposed;

        public UdpSkeletonSender(string host, int port, Action<string> logError = null)
        {
            if (string.IsNullOrEmpty(host))
                throw new ArgumentException("Host cannot be null or empty", nameof(host));
            if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort)
                throw new ArgumentOutOfRangeException(nameof(port), "Port must be between 0 and 65535.");

            _remoteEndPoint = ResolveEndpoint(host, port);
            _udpClient = new UdpClient();
            _logError = logError;
        }

        public void Send(SkeletonData skeleton)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(UdpSkeletonSender));

            try
            {
                var payload = SkeletonDataSerializer.Serialize(skeleton);
                lock (_sendLock)
                {
                    _udpClient.Send(payload, payload.Length, _remoteEndPoint);
                }
            }
            catch (Exception ex)
            {
                _logError?.Invoke($"UDP send failed: {ex.Message}");
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _udpClient.Close();
            var disposable = _udpClient as IDisposable;
            if (disposable != null)
            {
                disposable.Dispose();
            }
            _disposed = true;
        }

        private static IPEndPoint ResolveEndpoint(string host, int port)
        {
            IPAddress ip;
            if (IPAddress.TryParse(host, out ip))
            {
                return new IPEndPoint(ip, port);
            }

            var addresses = Dns.GetHostAddresses(host);
            if (addresses == null || addresses.Length == 0)
                throw new InvalidOperationException($"Unable to resolve host '{host}'.");

            return new IPEndPoint(addresses[0], port);
        }
    }
}

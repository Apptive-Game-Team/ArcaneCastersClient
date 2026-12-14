using System;
using Data;
using Global.Serialization;
using Newtonsoft.Json.Linq;

namespace LobbyScene
{
    public sealed class QueueLengthSubscription
    {
        private const float IdleTimeout = 45f;
        private const int MaxEventSize = 8192;
        private readonly Action<string, string> connect;
        private readonly Action disconnect;
        private Action<int?> listeners;
        private Server server;
        private string token;
        private int? current;
        private bool connected;
        private float deadline;
        private float retryDelay = 1f;
        private string buffer = string.Empty;
        private int? closedStatus;

        public QueueLengthSubscription(Action<string, string> connect, Action disconnect)
        {
            this.connect = connect;
            this.disconnect = disconnect;
        }

        public bool HasListeners => listeners != null;

        public void Subscribe(Action<int?> listener)
        {
            listeners += listener;
            listener(current);
        }

        public void Unsubscribe(Action<int?> listener)
        {
            listeners -= listener;
            if (!HasListeners) Reset();
        }

        public void Reset()
        {
            Stop();
            server = null;
            token = null;
            deadline = 0f;
            retryDelay = 1f;
        }

        public void Tick(Server target, string jwt, float now)
        {
            if (!HasListeners) return;
            if (server != target || token != jwt)
            {
                Reset();
                server = target;
                token = jwt;
            }

            if (!connected)
            {
                if (string.IsNullOrEmpty(token) || now < deadline) return;
                connected = true;
                deadline = now + IdleTimeout;
                connect(server.Api.Path("api", "match", "length", "events"), token);
                return;
            }

            // 수신 콜백에서 UnityWebRequest를 해제하지 않도록 다음 Update에서 처리한다.
            if (!closedStatus.HasValue && now < deadline) return;
            int status = closedStatus ?? 0;
            Stop();
            if (status >= 400 && status < 500 && status != 408 && status != 429)
            {
                deadline = float.PositiveInfinity;
                return;
            }
            deadline = now + retryDelay;
            retryDelay = Math.Min(30f, retryDelay * 2f);
        }

        public void Closed(int status)
        {
            if (connected) closedStatus ??= status;
        }

        public void Receive(string chunk, float now)
        {
            if (!connected || closedStatus.HasValue) return;
            buffer = (buffer + chunk).Replace("\r\n", "\n");
            int boundary;
            while ((boundary = buffer.IndexOf("\n\n", StringComparison.Ordinal)) >= 0)
            {
                if (boundary > MaxEventSize || !ReadEvent(buffer.Substring(0, boundary)))
                {
                    Closed(415);
                    return;
                }
                buffer = buffer.Substring(boundary + 2);
            }
            // 최초 인원 없이 주석만 오는 연결은 정상으로 간주하지 않는다.
            if (current.HasValue) deadline = now + IdleTimeout;
            if (buffer.Length > MaxEventSize) Closed(415);
        }

        private bool ReadEvent(string block)
        {
            string name = null;
            string data = null;
            foreach (string line in block.Split('\n'))
            {
                if (line.StartsWith("event:", StringComparison.Ordinal)) name = line.Substring(6).Trim();
                if (line.StartsWith("data:", StringComparison.Ordinal)) data += line.Substring(5).TrimStart() + "\n";
            }
            if (name != "queue-length") return true;
            if (!JsonCodec.TryDeserialize(data, out JObject payload) ||
                payload["length"]?.Type != JTokenType.Integer ||
                !int.TryParse(payload["length"].ToString(), out int length) || length < 0) return false;

            retryDelay = 1f;
            Publish(length);
            return true;
        }

        private void Stop()
        {
            if (connected)
            {
                connected = false;
                disconnect();
            }
            closedStatus = null;
            buffer = string.Empty;
            Publish(null);
        }

        private void Publish(int? length)
        {
            if (current == length) return;
            current = length;
            listeners?.Invoke(length);
        }
    }
}

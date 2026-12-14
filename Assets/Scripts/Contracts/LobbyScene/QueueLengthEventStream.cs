using System;
using Data;
using UnityEngine;
using UnityEngine.Scripting;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Text;
using UnityEngine.Networking;
#endif

namespace LobbyScene
{
    public sealed class QueueLengthEventStream : MonoBehaviour
    {
        private static QueueLengthEventStream shared;
        private QueueLengthSubscription subscription;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void ConnectQueueLengthEventStream(string objectName, string url, string token);

        [DllImport("__Internal")]
        private static extern void DisconnectQueueLengthEventStream();
#else
        private UnityWebRequest request;
#endif

        public static void Subscribe(Action<int?> listener)
        {
            if (shared == null)
            {
                shared = new GameObject(nameof(QueueLengthEventStream)).AddComponent<QueueLengthEventStream>();
                shared.subscription = new QueueLengthSubscription(shared.Connect, shared.Disconnect);
            }
            shared.subscription.Subscribe(listener);
        }

        public static void Unsubscribe(Action<int?> listener)
        {
            if (shared == null) return;
            shared.subscription.Unsubscribe(listener);
            if (shared.subscription.HasListeners) return;

            // 같은 프레임에 화면을 다시 열어도 SendMessage가 이전 오브젝트를 찾지 않게 한다.
            shared.gameObject.SetActive(false);
            Destroy(shared.gameObject);
            shared = null;
        }

        private void OnDestroy()
        {
            subscription?.Reset();
            if (shared == this) shared = null;
        }

        private void Update()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (request != null && request.isDone) subscription.Closed((int)request.responseCode);
#endif
            subscription.Tick(ServerList.MatchingServer, Server.JwtTokenProvider?.Invoke(), Time.unscaledTime);
        }

        private void Connect(string url, string token)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            ConnectQueueLengthEventStream(gameObject.name, url, token);
#else
            request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET, new StreamHandler(OnQueueLengthChunk), null);
            request.SetRequestHeader("Accept", "text/event-stream");
            Server.SetAuthorization(request);
            request.SendWebRequest();
#endif
        }

        private void Disconnect()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            DisconnectQueueLengthEventStream();
#else
            request.Abort();
            request.Dispose();
            request = null;
#endif
        }

        [Preserve]
        public void OnQueueLengthChunk(string chunk)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (request.responseCode >= 400) return;
            string contentType = request.GetResponseHeader("Content-Type");
            if (contentType != null && !contentType.StartsWith("text/event-stream", StringComparison.OrdinalIgnoreCase))
            {
                subscription.Closed(415);
                return;
            }
#endif
            subscription.Receive(chunk, Time.unscaledTime);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [Preserve]
        public void OnQueueLengthClosed(string status)
        {
            subscription.Closed(int.TryParse(status, out int code) ? code : 0);
        }
#else
        private sealed class StreamHandler : DownloadHandlerScript
        {
            private readonly Action<string> receive;
            private readonly Decoder decoder = Encoding.UTF8.GetDecoder();
            private readonly char[] chars = new char[Encoding.UTF8.GetMaxCharCount(4096)];

            public StreamHandler(Action<string> receive) : base(new byte[4096])
            {
                this.receive = receive;
            }

            protected override bool ReceiveData(byte[] data, int dataLength)
            {
                if (data == null || dataLength == 0) return true;
                int count = decoder.GetChars(data, 0, dataLength, chars, 0);
                receive(new string(chars, 0, count));
                return true;
            }
        }
#endif
    }
}

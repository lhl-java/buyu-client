using System;
using System.Collections;
#if BUYU_PACKAGED_WEBGL
using System.Runtime.InteropServices;
#else
using UnityEngine.Networking;
#endif

namespace BuyuClient.Net
{
    // The API and CDN use the same transport. Never attach player credentials to art.
    internal sealed class BuyuHttp
    {
        public byte[] Data { get; private set; }
        public string Error { get; private set; }

        public IEnumerator Api(string url, byte[] json = null)
            => Send(url, json, BuyuSessionAuth.Token, 10, null, null);

        public IEnumerator Download(string url, Action<long> progress, Func<bool> cancelled)
            => Send(url, null, null, 45, progress, cancelled);

#if BUYU_PACKAGED_WEBGL
        [DllImport("__Internal")] private static extern int BuyuFetchStart(string url, byte[] body, int length, string token, int timeout);
        [DllImport("__Internal")] private static extern int BuyuFetchPoll(int id);
        [DllImport("__Internal")] private static extern int BuyuFetchSize(int id);
        [DllImport("__Internal")] private static extern void BuyuFetchCopy(int id, [Out] byte[] dest);
        [DllImport("__Internal")] private static extern void BuyuFetchRelease(int id);
#endif

        private IEnumerator Send(string url, byte[] body, string token, int timeout, Action<long> progress, Func<bool> cancelled)
        {
#if BUYU_PACKAGED_WEBGL
            int id = BuyuFetchStart(url, body, body?.Length ?? -1, token, timeout);
            try
            {
                int status;
                while ((status = BuyuFetchPoll(id)) == 0)
                {
                    if (cancelled?.Invoke() == true) yield break;
                    progress?.Invoke(BuyuFetchSize(id));
                    yield return null;
                }
                if (status < 200 || status >= 300)
                {
                    Error = status == -2 ? "Request timeout" : status < 0 ? "Network error" : "HTTP " + status;
                    yield break;
                }
                Data = new byte[BuyuFetchSize(id)];
                if (Data.Length > 0) BuyuFetchCopy(id, Data);
            }
            finally { BuyuFetchRelease(id); }
#else
            using var request = new UnityWebRequest(url, body == null ? "GET" : "POST");
            request.downloadHandler = new DownloadHandlerBuffer();
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.SetRequestHeader("Content-Type", "application/json");
            }
            if (!string.IsNullOrEmpty(token)) request.SetRequestHeader("Authorization", "Bearer " + token);
            request.timeout = timeout;
            var operation = request.SendWebRequest();
            while (!operation.isDone)
            {
                if (cancelled?.Invoke() == true) { request.Abort(); yield break; }
                progress?.Invoke((long)request.downloadedBytes);
                yield return null;
            }
            if (request.result == UnityWebRequest.Result.Success) Data = request.downloadHandler.data;
            else Error = request.error;
#endif
        }
    }
}

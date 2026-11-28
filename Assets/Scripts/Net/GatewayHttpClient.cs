using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace BuyuClient.Net
{
    [Serializable]
    public sealed class ServerZoneInfo
    {
        public uint zone_id;
        public string name;
        public string status;
        public string load_level;
        public bool recommended;
    }

    [Serializable]
    public sealed class ServerListResponse
    {
        public ServerZoneInfo[] zones;
    }

    [Serializable]
    public sealed class AssignGateRequest
    {
        public uint zone_id;
        public string account;
        public string device_id;
        public string queue_token;
    }

    [Serializable]
    public sealed class AssignGateResponse
    {
        public const int CodeOk = 0;
        public const int CodeQueueing = 100;

        public int code;
        public string gate_ip;
        public uint gate_port;
        public uint gate_ws_port;
        public string token_payload;
        public string token_signature;
        public long token_deadline;
        public string queue_token;
        public long retry_after_ms;
        public string error;
    }

    /// <summary>
    /// HTTP client for xuanming-server-mmo Java gateway_node (:8081).
    /// Supports both native and WebGL2 (UnityWebRequest).
    /// </summary>
    public sealed class GatewayHttpClient
    {
        private readonly string _baseUrl;

        public GatewayHttpClient(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
        }

        public IEnumerator GetServerList(Action<ServerListResponse> onOk, Action<string> onError)
        {
            using var req = UnityWebRequest.Get($"{_baseUrl}/api/server-list");
            req.timeout = 10;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(req.error);
                yield break;
            }
            onOk?.Invoke(JsonUtility.FromJson<ServerListResponse>(req.downloadHandler.text));
        }

        public IEnumerator AssignGate(AssignGateRequest payload, Action<AssignGateResponse> onOk, Action<string> onError)
        {
            string json = JsonUtility.ToJson(payload);
            byte[] body = Encoding.UTF8.GetBytes(json);

            using var req = new UnityWebRequest($"{_baseUrl}/api/assign-gate", UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 10;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(req.error);
                yield break;
            }
            onOk?.Invoke(JsonUtility.FromJson<AssignGateResponse>(req.downloadHandler.text));
        }
    }
}

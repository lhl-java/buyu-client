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
    public sealed class FishingRoomSummaryDto
    {
        public ulong room_id;
        public string room_code;
        public uint sea_zone;
        public string sea_name;
        public int occupied_seats;
        public int max_seats;
        public uint min_bet;
        public uint max_bet;
    }

    [Serializable]
    public sealed class FishingRoomListResponse
    {
        public FishingRoomSummaryDto[] rooms;
    }

    [Serializable]
    public sealed class JoinSeaHttpRequest
    {
        public ulong player_id;
        public string display_name;
        public uint portrait_index;
        public uint sea_zone;
        public ulong preferred_room_id;
        public uint rotation_mode;
        public bool private_room;
        public bool allow_bots = true;
    }

    [Serializable]
    public sealed class JoinSeaHttpResponse
    {
        public int code;
        public string error;
        public ulong room_id;
        public string room_code;
        public uint sea_zone;
        public uint seat_index;
        public bool is_private;
        public bool is_host;
        public bool allow_bots;
        public string battle_host;
        public uint battle_tcp_port;
        public uint battle_ws_port;
        public bool battle_ws_tls;
        public string ticket_payload;
        public string ticket_signature;
        public long ticket_deadline_sec;
    }

    /// <summary>
    /// HTTP client for buyu-fishing-server match/room endpoints (:8081).
    /// Uses UnityWebRequest across all 5 platforms: PC, Android, iOS, WebGL, WeChat Mini-Game.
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
            yield return GetJson($"{_baseUrl}/api/server-list", onOk, onError);
        }

        public IEnumerator GetRooms(uint seaZoneFilter, Action<FishingRoomListResponse> onOk, Action<string> onError)
        {
            string url = seaZoneFilter > 0
                ? $"{_baseUrl}/api/fishing/rooms?sea_zone={seaZoneFilter}"
                : $"{_baseUrl}/api/fishing/rooms";
            yield return GetJson(url, onOk, onError);
        }

        public IEnumerator JoinSea(JoinSeaHttpRequest payload, Action<JoinSeaHttpResponse> onOk, Action<string> onError)
        {
            yield return PostJson($"{_baseUrl}/api/fishing/join-sea", payload, onOk, onError);
        }

        private static IEnumerator GetJson<TResp>(string url, Action<TResp> onOk, Action<string> onError)
        {
            using var req = UnityWebRequest.Get(url);
            req.timeout = 10;
            BuyuSessionAuth.Apply(req);
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(req.error);
                yield break;
            }
            onOk?.Invoke(JsonUtility.FromJson<TResp>(req.downloadHandler.text));
        }

        private static IEnumerator PostJson<TReq, TResp>(string url, TReq payload, Action<TResp> onOk, Action<string> onError)
        {
            string json = JsonUtility.ToJson(payload);
            byte[] body = Encoding.UTF8.GetBytes(json);

            using var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            BuyuSessionAuth.Apply(req);
            req.timeout = 10;
            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(req.error);
                yield break;
            }
            onOk?.Invoke(JsonUtility.FromJson<TResp>(req.downloadHandler.text));
        }
    }
}

using UnityEngine;
#if !BUYU_PACKAGED_WEBGL
using UnityEngine.Networking;
#endif

namespace BuyuClient.Net
{
    /// <summary>
    /// Server-issued session (player id + signed token from /api/player/login), persisted across launches
    /// and sent as "Authorization: Bearer" on every meta / matchmaking request.
    /// </summary>
    public static class BuyuSessionAuth
    {
        private const string TokenKey = "buyu.session_token";
        private const string PlayerKey = "buyu.player_id";

        private static bool _ephemeral;
        private static string _memoryToken;

        public static string Token => _ephemeral
            ? (_memoryToken ?? string.Empty)
            : (_memoryToken ?? PlayerPrefs.GetString(TokenKey, string.Empty));

        public static ulong SavedPlayerId => _ephemeral
            ? 0
            : (ulong.TryParse(PlayerPrefs.GetString(PlayerKey, string.Empty), out ulong id) ? id : 0);

        // Isolates multi-window/multi-tab test clients that specify an explicit UID from shared PlayerPrefs.
        public static void UseEphemeralSession()
        {
            _ephemeral = true;
            _memoryToken = string.Empty;
        }

        public static void Save(ulong playerId, string token)
        {
            _memoryToken = token ?? string.Empty;
            if (_ephemeral) return;
            PlayerPrefs.SetString(TokenKey, _memoryToken);
            PlayerPrefs.SetString(PlayerKey, playerId.ToString());
            PlayerPrefs.Save();
        }

#if !BUYU_PACKAGED_WEBGL
        public static void Apply(UnityWebRequest req)
        {
            string token = Token;
            if (!string.IsNullOrEmpty(token))
                req.SetRequestHeader("Authorization", "Bearer " + token);
        }
#endif
    }
}

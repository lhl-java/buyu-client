using UnityEngine;
using UnityEngine.Networking;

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

        public static string Token => PlayerPrefs.GetString(TokenKey, string.Empty);

        public static ulong SavedPlayerId =>
            ulong.TryParse(PlayerPrefs.GetString(PlayerKey, string.Empty), out ulong id) ? id : 0;

        public static void Save(ulong playerId, string token)
        {
            PlayerPrefs.SetString(TokenKey, token ?? string.Empty);
            PlayerPrefs.SetString(PlayerKey, playerId.ToString());
            PlayerPrefs.Save();
        }

        public static void Apply(UnityWebRequest req)
        {
            string token = Token;
            if (!string.IsNullOrEmpty(token))
                req.SetRequestHeader("Authorization", "Bearer " + token);
        }
    }
}

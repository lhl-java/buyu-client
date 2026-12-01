using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace BuyuClient.Net
{
    public sealed class CannonStateDto
    {
        public uint cannon_id;
        public string name;
        public bool unlocked;
        public uint level;
        public uint power_pct;
    }

    public sealed class EncyclopediaEntryDto
    {
        public uint species_index;
        public string actor_id;
        public uint caught_count;
        public long best_reward;
        public bool claimed_first;
    }

    public sealed class TaskProgressDto
    {
        public string id;
        public string title;
        public string description;
        public uint target;
        public uint current;
        public long reward_coins;
        public uint reward_shards;
        public bool claimed;
    }

    public sealed class SignInDayDto
    {
        public int day;
        public string title;
        public string icon_id;
        public long coins;
        public uint shards;
        public string item_id;
        public uint item_count;
        public bool claimed;
    }

    public sealed class EventNodeDto
    {
        public int node_id;
        public string title;
        public uint required_fish;
        public long reward_coins;
        public uint reward_shards;
        public uint reward_shells;
        public bool claimed;
    }

    public sealed class MailItemDto
    {
        public ulong mail_id;
        public string title;
        public string body;
        public long sent_at_sec;
        public long reward_coins;
        public uint reward_shards;
        public uint reward_shells;
        public string item_id;
        public uint item_count;
        public bool claimed;
    }

    public sealed class ShopItemDto
    {
        public string id;
        public string title;
        public string description;
        public string icon_id;
        public string currency;
        public long price;
        public string grant_item_id;
        public uint grant_count;
    }

    public sealed class FriendEntryDto
    {
        public ulong player_id;
        public string display_name;
        public uint portrait_index;
        public bool online;
        public uint sea_zone;
        public ulong room_id;
    }

    public sealed class RankEntryDto
    {
        public int rank;
        public ulong player_id;
        public string display_name;
        public uint portrait_index;
        public long score;
    }

    public sealed class PlayerProfileDto
    {
        public ulong player_id;
        public string display_name;
        public uint portrait_index;
        public long coins;
        public long jade;
        public uint shards;
        public uint shells;
        public uint equipped_cannon;
        public uint total_caught;
        public uint total_shots;
        public uint boss_kills;
        public uint skill_casts;
        public long biggest_catch;
        public int signin_days_done;
        public int relief_claims_today;
        public List<CannonStateDto> cannons = new();
        public Dictionary<string, uint> bag = new();
        public Dictionary<uint, EncyclopediaEntryDto> encyclopedia = new();
        public List<TaskProgressDto> daily_tasks = new();
        public List<TaskProgressDto> achievements = new();
        public List<SignInDayDto> signin = new();
        public List<EventNodeDto> event_nodes = new();
        public List<MailItemDto> mails = new();
        public List<ulong> friend_ids = new();
    }

    public sealed class MetaProfileResponse
    {
        public int code;
        public string error;
        public string message;
        public long granted_coins;
        public int remaining_today;
        public PlayerProfileDto profile;
        public List<ShopItemDto> shop;
    }

    public sealed class FriendsListResponse
    {
        public int code;
        public string error;
        public List<FriendEntryDto> friends;
    }

    public sealed class RankingResponse
    {
        public int code;
        public string tab;
        public List<RankEntryDto> entries;
    }

    /// <summary>
    /// Cross-platform (PC/Android/iOS/WebGL/WeChat) HTTP client for all Buyu
    /// meta-game systems (Login, Profile, Cannons, Bag, Shop, Encyclopedia,
    /// Tasks, Achievements, Sign-in, Events, Mail, Friends, Ranking).
    /// </summary>
    public sealed class BuyuMetaApiClient
    {
        private readonly string _baseUrl;

        public BuyuMetaApiClient(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
        }

        public IEnumerator Login(ulong playerId, string displayName, uint portraitIndex, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/player/login", new { player_id = playerId, display_name = displayName, portrait_index = portraitIndex }, onOk, onError);

        public IEnumerator UpdateProfile(ulong playerId, string displayName, uint portraitIndex, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/player/profile", new { player_id = playerId, display_name = displayName, portrait_index = portraitIndex }, onOk, onError);

        public IEnumerator ClaimDailyRelief(ulong playerId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/player/relief", new { player_id = playerId }, onOk, onError);

        public IEnumerator UnlockCannon(ulong playerId, uint cannonId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/cannon/unlock", new { player_id = playerId, cannon_id = cannonId }, onOk, onError);

        public IEnumerator UpgradeCannon(ulong playerId, uint cannonId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/cannon/upgrade", new { player_id = playerId, cannon_id = cannonId }, onOk, onError);

        public IEnumerator UseBagItem(ulong playerId, string itemId, uint count, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/bag/use", new { player_id = playerId, item_id = itemId, count }, onOk, onError);

        public IEnumerator BuyShopItem(ulong playerId, string shopId, uint count, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/shop/buy", new { player_id = playerId, shop_id = shopId, count }, onOk, onError);

        public IEnumerator ClaimEncyclopediaFirst(ulong playerId, uint speciesIndex, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/encyclopedia/claim", new { player_id = playerId, species_index = speciesIndex }, onOk, onError);

        public IEnumerator ClaimTask(ulong playerId, string taskId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/task/claim", new { player_id = playerId, task_id = taskId }, onOk, onError);

        public IEnumerator ClaimAchievement(ulong playerId, string achievementId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/achievement/claim", new { player_id = playerId, achievement_id = achievementId }, onOk, onError);

        public IEnumerator ClaimSignIn(ulong playerId, int day, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/signin/claim", new { player_id = playerId, day }, onOk, onError);

        public IEnumerator ClaimEventNode(ulong playerId, int nodeId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/event/claim", new { player_id = playerId, node_id = nodeId }, onOk, onError);

        public IEnumerator ClaimMail(ulong playerId, ulong mailId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/mail/claim", new { player_id = playerId, mail_id = mailId }, onOk, onError);

        public IEnumerator ListFriends(ulong playerId, Action<FriendsListResponse> onOk, Action<string> onError)
            => Get($"/api/friends?player_id={playerId}", onOk, onError);

        public IEnumerator AddFriend(ulong playerId, ulong friendId, Action<FriendsListResponse> onOk, Action<string> onError)
            => Post("/api/friends/add", new { player_id = playerId, friend_id = friendId }, onOk, onError);

        public IEnumerator GetRanking(string tab, Action<RankingResponse> onOk, Action<string> onError)
            => Get($"/api/ranking?tab={UnityWebRequest.EscapeURL(tab ?? "coins")}", onOk, onError);

        private IEnumerator Get<T>(string path, Action<T> onOk, Action<string> onError)
        {
            using var req = UnityWebRequest.Get(_baseUrl + path);
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(req.error);
                yield break;
            }
            try
            {
                onOk?.Invoke(JsonConvert.DeserializeObject<T>(req.downloadHandler.text));
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex.Message);
            }
        }

        private IEnumerator Post<T>(string path, object bodyObj, Action<T> onOk, Action<string> onError)
        {
            string json = JsonConvert.SerializeObject(bodyObj);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using var req = new UnityWebRequest(_baseUrl + path, UnityWebRequest.kHttpVerbPOST);
            req.uploadHandler = new UploadHandlerRaw(bytes);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 10;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                onError?.Invoke(req.error);
                yield break;
            }
            try
            {
                onOk?.Invoke(JsonConvert.DeserializeObject<T>(req.downloadHandler.text));
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex.Message);
            }
        }

        /// <summary>
        /// Local fallback profile when running offline without buyu-fishing-server.
        /// </summary>
        public static PlayerProfileDto CreateOfflineFallbackProfile(ulong playerId, string name, uint portraitIndex)
        {
            string[] names = { "葫芦炮", "云纹炮", "莲华炮", "雷霆炮", "玄冰炮", "龙吟炮" };
            var p = new PlayerProfileDto
            {
                player_id = playerId,
                display_name = string.IsNullOrEmpty(name) ? "青云渔仙" : name,
                portrait_index = portraitIndex % 6,
                coins = 20000,
                jade = 200,
                shards = 30,
                shells = 25,
                equipped_cannon = 1,
                bag = new Dictionary<string, uint>
                {
                    ["ice"] = 5, ["thunder"] = 3, ["jade-shard"] = 30, ["net"] = 5,
                    ["key"] = 2, ["shell"] = 25, ["chest"] = 2, ["coin-pouch"] = 3, ["pearl"] = 2,
                },
            };
            for (uint i = 0; i < 6; i++)
                p.cannons.Add(new CannonStateDto { cannon_id = i + 1, name = names[i], unlocked = i == 0, level = 1, power_pct = i * 4 });
            p.daily_tasks.Add(new TaskProgressDto { id = "daily_shots_20", title = "初试仙炮", description = "发射 20 发灵弹", target = 20, reward_coins = 2000, reward_shards = 5 });
            p.daily_tasks.Add(new TaskProgressDto { id = "daily_catch_15", title = "满载而归", description = "累计捕获 15 条灵鱼", target = 15, reward_coins = 3500, reward_shards = 10 });
            p.achievements.Add(new TaskProgressDto { id = "ach_catch_50", title = "灵海渔徒", description = "生涯捕获 50 条鱼", target = 50, reward_coins = 8000, reward_shards = 15 });
            string[] signIcons = { "icons/coin", "icons/jade-shard", "icons/ice", "icons/net", "icons/key", "icons/pearl", "icons/chest" };
            for (int d = 1; d <= 7; d++)
                p.signin.Add(new SignInDayDto { day = d, title = $"第{d}日", icon_id = signIcons[d - 1], coins = d * 1500 });
            p.event_nodes.Add(new EventNodeDto { node_id = 1, title = "蓬莱浅滩", required_fish = 5, reward_coins = 3000, reward_shards = 8, reward_shells = 5 });
            p.event_nodes.Add(new EventNodeDto { node_id = 2, title = "珊瑚灵礁", required_fish = 20, reward_coins = 6000, reward_shards = 15, reward_shells = 10 });
            p.mails.Add(new MailItemDto { mail_id = 1, title = "仙港启航礼", body = "离线体验模式：启动 buyu-fishing-server 即可联网保存全部进度。", reward_coins = 5000, reward_shards = 15 });
            return p;
        }
    }
}

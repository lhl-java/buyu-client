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

    public sealed class EthicalPolicyDto
    {
        public bool pay_to_win;
        public bool gacha_for_stats;
        public bool forced_interstitials;
        public bool stamina_lock;
        public bool season_wipe_pass;
        public string summary;
    }

    [Serializable]
    public sealed class BagItemEntryDto
    {
        public string item_id;
        public uint count;
    }

    [Serializable]
    public sealed class EquippedCosmeticEntryDto
    {
        public string slot;
        public string cosmetic_id;
    }

    [Serializable]
    public sealed class CosmeticItemDto
    {
        public string id;
        public string slot;
        public string title;
        public string description;
        public string icon_id;
        public string currency;
        public long price;
        public int combat_bonus; // Hard constraint: ALWAYS 0
        public string stat_bonus;
        public bool shared_for_table;
        public string badge_text;
    }

    [Serializable]
    public sealed class CosmeticBundleDto
    {
        public string id;
        public string title;
        public string description;
        public string icon_id;
        public string currency;
        public long original_price;
        public long bundle_price;
        public int discount_pct;
        public int combat_bonus; // Hard constraint: ALWAYS 0
        public List<string> cosmetic_ids = new();
    }

    public sealed class TravelPassTierDto
    {
        public int tier;
        public uint required_xp;
        public string free_title;
        public long free_coins;
        public uint free_shards;
        public uint free_shells;
        public string free_item_id;
        public uint free_item_count;
        public string free_cosmetic_id;
        public string deluxe_title;
        public long deluxe_jade;
        public string deluxe_cosmetic_id;
    }

    [Serializable]
    public sealed class EntitlementOfferDto
    {
        public string id;
        public string tier_scope;
        public string title;
        public string description;
        public string price_display;
        public string icon_id;
        public int combat_bonus; // Hard constraint: ALWAYS 0
        public bool never_expires;
        public List<string> grant_cosmetics = new();
        public long grant_bonus_jade;
        public bool skips_rewarded_ad;
    }

    [Serializable]
    public sealed class MonetizationCatalogDto
    {
        public EthicalPolicyDto policy;
        public List<CosmeticItemDto> cosmetics = new();
        public List<CosmeticBundleDto> bundles = new();
        public List<TravelPassTierDto> travel_pass = new();
        public List<EntitlementOfferDto> entitlements = new();
        public int voluntary_ad_daily_cap = 5;
    }

    public sealed class MonetizationCatalogResponse
    {
        public int code;
        public string error;
        public MonetizationCatalogDto catalog;
    }

    public sealed class TournamentCupSpecDto
    {
        public string id;
        public string title;
        public string subtitle;
        public string description;
        public long entry_fee_coins;
        public long fair_chips_per_round;
        public uint total_rounds;
        public List<uint> round_durations_sec = new();
        public List<uint> round_sea_zones = new();
        public long champion_coins;
        public uint champion_shards;
        public uint champion_shells;
        public uint champion_tier_points;
        public string icon_id;
        public string champion_cosmetic_id;
    }

    public sealed class TournamentTierSpecDto
    {
        public int tier;
        public string name;
        public uint required_points;
        public long reward_coins;
        public uint reward_shards;
        public string reward_cosmetic_id;
    }

    public sealed class TournamentCatalogDto
    {
        public string fair_rule_summary;
        public List<TournamentCupSpecDto> cups = new();
        public List<TournamentTierSpecDto> tiers = new();
    }

    public sealed class TournamentCatalogResponse
    {
        public int code;
        public string error;
        public TournamentCatalogDto tournament;
    }

    public sealed class TournamentJoinResponse
    {
        public int code;
        public string error;
        public ulong tournament_id;
        public string cup_title;
        public ulong room_id;
        public uint sea_zone;
        public uint seat_index;
        public string battle_host;
        public uint battle_tcp_port;
        public uint battle_ws_port;
        public bool battle_ws_tls;
        public string ticket_payload;
        public string ticket_signature;
        public long ticket_deadline_sec;
        public PlayerProfileDto profile;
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
        public List<BagItemEntryDto> bag_list = new();
        public Dictionary<uint, EncyclopediaEntryDto> encyclopedia = new();
        public List<EncyclopediaEntryDto> encyclopedia_list = new();
        public List<TaskProgressDto> daily_tasks = new();
        public List<TaskProgressDto> achievements = new();
        public List<SignInDayDto> signin = new();
        public List<EventNodeDto> event_nodes = new();
        public List<MailItemDto> mails = new();
        public List<ulong> friend_ids = new();
        public List<string> owned_cosmetics = new();
        public Dictionary<string, string> equipped_cosmetics = new();
        public List<EquippedCosmeticEntryDto> equipped_cosmetic_list = new();
        public Dictionary<string, bool> entitlements = new();
        public List<string> entitlement_list = new();
        public uint travel_pass_xp;
        public List<int> travel_pass_free_claimed = new();
        public List<int> travel_pass_deluxe_claimed = new();
        public int voluntary_ad_claims_today;
        public uint tournament_points;
        public int tournament_tier;
        public string tournament_tier_name = "灵海新秀";
        public uint tournament_wins;
        public uint tournament_played;
        public uint best_tournament_round;
    }

    public sealed class MetaProfileResponse
    {
        public int code;
        public string error;
        public string message;
        public bool ad_skipped;
        public long granted_coins;
        public int remaining_today;
        public PlayerProfileDto profile;
        public List<ShopItemDto> shop;
        public MonetizationCatalogDto monetization;
        public TournamentCatalogDto tournament;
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

        public IEnumerator GetMonetizationCatalog(Action<MonetizationCatalogResponse> onOk, Action<string> onError)
            => Get("/api/monetization/catalog", onOk, onError);

        public IEnumerator BuyCosmetic(ulong playerId, string cosmeticId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/buy-cosmetic", new { player_id = playerId, cosmetic_id = cosmeticId }, onOk, onError);

        public IEnumerator BuyCosmeticBundle(ulong playerId, string bundleId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/buy-bundle", new { player_id = playerId, bundle_id = bundleId }, onOk, onError);

        public IEnumerator GiftCosmetic(ulong senderId, ulong recipientId, string cosmeticId, string greeting, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/gift-cosmetic", new { sender_id = senderId, recipient_id = recipientId, cosmetic_id = cosmeticId, greeting = greeting ?? string.Empty }, onOk, onError);

        public IEnumerator EquipCosmetic(ulong playerId, string slot, string cosmeticId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/equip-cosmetic", new { player_id = playerId, slot, cosmetic_id = cosmeticId }, onOk, onError);

        public IEnumerator ClaimTravelPass(ulong playerId, int tier, bool deluxe, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/claim-pass", new { player_id = playerId, tier, deluxe }, onOk, onError);

        public IEnumerator ClaimVoluntaryAdReward(ulong playerId, string placement, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/voluntary-ad-reward", new { player_id = playerId, placement = placement ?? "harbor_bonus" }, onOk, onError);

        public IEnumerator UnlockEntitlement(ulong playerId, string entitlementId, string platformChannel, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/unlock-entitlement", new { player_id = playerId, entitlement_id = entitlementId, platform_channel = platformChannel }, onOk, onError);

        public IEnumerator GetTournamentCatalog(Action<TournamentCatalogResponse> onOk, Action<string> onError)
            => Get("/api/tournament/catalog", onOk, onError);

        public IEnumerator JoinTournament(ulong playerId, string displayName, uint portraitIndex, string cupId, Action<TournamentJoinResponse> onOk, Action<string> onError)
            => Post("/api/tournament/join", new { player_id = playerId, display_name = displayName, portrait_index = portraitIndex, cup_id = cupId }, onOk, onError);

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

        public static MonetizationCatalogDto CreateOfflineMonetizationCatalog()
        {
            return new MonetizationCatalogDto
            {
                policy = new EthicalPolicyDto
                {
                    pay_to_win = false,
                    gacha_for_stats = false,
                    forced_interstitials = false,
                    stamina_lock = false,
                    season_wipe_pass = false,
                    summary = "不肝不氪、不像上班、随时玩：零数值售卖、零抽卡赌数值、零强制插屏广告、零体力卡死；游历通行证永不过期；纯外观明码直购。",
                },
                cosmetics = new List<CosmeticItemDto>
                {
                    new() { id = "cos_frame_fortune_gold", slot = "frame", title = "招财金元宝头像框", description = "道家 Q 版新春招财祥云元宝头像框，大厅与渔桌同步展示", icon_id = "ui/monetization-v1/fortune-portrait-frame", currency = "jade", price = 60, stat_bonus = "0 数值加成（纯外观）" },
                    new() { id = "cos_room_spring_banquet", slot = "room_theme", title = "新春聚宝海宴 · 同桌共享主题", description = "一人拥有进入任意 4 人渔桌，全桌道友共享新春招财氛围！", icon_id = "ui/spring-festival-v1/harbor-festive-garland", currency = "jade", price = 120, stat_bonus = "0 数值加成（全桌共享视觉）", shared_for_table = true },
                    new() { id = "cos_bubble_spring_lantern", slot = "chat_bubble", title = "新春花灯聊天气泡", description = "渔桌快捷战术表情与同桌喊话自带福灯招财装饰", icon_id = "icons/multiplayer-v3/table-red-packet", currency = "shells", price = 25, stat_bonus = "0 数值加成（纯外观）" },
                    new() { id = "cos_title_fortune_master", slot = "title", title = "限定称号 · 八方来财", description = "仙港名片与渔桌名牌旁展示「八方来财」祥瑞称号", icon_id = "icons/multiplayer-v3/fishing-race-crown", currency = "shells", price = 30, stat_bonus = "0 数值加成（纯外观）", badge_text = "八方来财" },
                    new() { id = "cos_trail_gold_jade", slot = "cannon_aura", title = "玉金流光炮台光环", description = "炮台底座流转青玉暖金瑞气，不影响任何捕获数值", icon_id = "icons/cannon-skin", currency = "jade", price = 90, combat_bonus = 0, stat_bonus = "0 数值加成（纯外观）" },
                },
                bundles = new List<CosmeticBundleDto>
                {
                    new() { id = "bundle_spring_fortune_set", title = "新春招财全套外观组合包（8折）", description = "招财头像框 + 全桌共享「新春聚宝海宴」主题 + 玉金光环；已拥有单品自动折减，0 数值加成！", icon_id = "ui/spring-festival-v1/harbor-festive-garland", currency = "jade", original_price = 270, bundle_price = 216, discount_pct = 20, combat_bonus = 0, cosmetic_ids = new List<string> { "cos_frame_fortune_gold", "cos_room_spring_banquet", "cos_trail_gold_jade" } },
                    new() { id = "bundle_social_joy_pack", title = "同桌欢聚祥瑞装饰包（8折）", description = "新春花灯聊天气泡 + 限定称号「八方来财」；已拥有单品自动扣减，0 数值加成！", icon_id = "icons/multiplayer-v3/table-red-packet", currency = "shells", original_price = 55, bundle_price = 44, discount_pct = 20, combat_bonus = 0, cosmetic_ids = new List<string> { "cos_bubble_spring_lantern", "cos_title_fortune_master" } },
                },
                travel_pass = new List<TravelPassTierDto>
                {
                    new() { tier = 1, required_xp = 50, free_title = "灵币 +2,500", free_coins = 2500, deluxe_title = "灵玉 +30", deluxe_jade = 30 },
                    new() { tier = 2, required_xp = 150, free_title = "冰封符×3 + 灵玉碎片×10", free_shards = 10, deluxe_title = "纯外观：新春花灯聊天气泡", deluxe_cosmetic_id = "cos_bubble_spring_lantern" },
                    new() { tier = 3, required_xp = 300, free_title = "灵币 +5,000 + 灵贝×10", free_coins = 5000, free_shells = 10, deluxe_title = "灵玉 +50", deluxe_jade = 50 },
                    new() { tier = 4, required_xp = 500, free_title = "雷网符×3 + 灵玉碎片×20", free_shards = 20, deluxe_title = "纯外观：招财金元宝头像框", deluxe_cosmetic_id = "cos_frame_fortune_gold" },
                    new() { tier = 5, required_xp = 800, free_title = "仙海宝箱×2 + 灵币 +8,000", free_coins = 8000, deluxe_title = "纯外观：玉金流光炮台光环", deluxe_cosmetic_id = "cos_trail_gold_jade" },
                    new() { tier = 6, required_xp = 1200, free_title = "免费纯外观称号：八方来财 + 灵币 +12,000", free_coins = 12000, free_cosmetic_id = "cos_title_fortune_master", deluxe_title = "全桌共享主题：新春聚宝海宴", deluxe_cosmetic_id = "cos_room_spring_banquet" },
                },
                entitlements = new List<EntitlementOfferDto>
                {
                    new() { id = "ad_free_forever", tier_scope = "minigame_web", title = "永久免广告特权卡", description = "小游戏/网页端一次性买断：永久跳过全部自愿激励视频广告，直接秒领福礼（永无强制插屏）！", price_display = "¥18 一次性永久", icon_id = "icons/monetization-v1/ad-free-card", never_expires = true, grant_bonus_jade = 60, skips_rewarded_ad = true },
                    new() { id = "travel_pass_deluxe", tier_scope = "all_platform", title = "永不过期 · 游历通行证典藏轨", description = "一次解锁永久有效、绝不赛季清零逼肝！随时上线打几把即可逐步领满外观。", price_display = "¥12 永不过期", icon_id = "icons/monetization-v1/travel-pass-emblem", never_expires = true },
                    new() { id = "dlc_spring_palace_pack", tier_scope = "pc_console_dlc", title = "新春招财海宴扩展包 (PC/主机 DLC)", description = "买断端内容 DLC：立即解锁全桌共享春节主题 + 招财头像框 + 180 灵玉（0 数值加成）。", price_display = "¥15 内容 DLC", icon_id = "ui/spring-festival-v1/harbor-festive-garland", never_expires = true, grant_bonus_jade = 180 },
                    new() { id = "dlc_classics_wardrobe", tier_scope = "pc_console_dlc", title = "三界名将祥瑞外观礼盒 (PC/主机 DLC)", description = "买断端纯外观礼盒：解锁花灯气泡 + 八方来财称号 + 玉金光环（0 数值加成）。", price_display = "¥12 内容 DLC", icon_id = "ui/monetization-v1/fortune-portrait-frame", never_expires = true, grant_bonus_jade = 80 },
                },
                voluntary_ad_daily_cap = 5,
            };
        }

        public static TournamentCatalogDto CreateOfflineTournamentCatalog()
        {
            return new TournamentCatalogDto
            {
                fair_rule_summary = "100% 公平竞技：全员统一免费赛场筹码、零数值碾压、随时报名秒开；3 轮淘汰晋级（海选 4 进 2 → 半决赛 4 进 2 → 巅峰决赛），仙渔段位永不清零、永不掉段！",
                cups = new List<TournamentCupSpecDto>
                {
                    new() { id = "cup_rookie_spring", title = "青澜新秀晋级杯", subtitle = "免费报名 · 3 轮快速晋级 · 随时秒开", description = "第1轮青澜浅海(4进2) → 第2轮灵珊瑚礁(4进2) → 第3轮东海龙宫巅峰决赛；全员 10,000 免费公平筹码！", entry_fee_coins = 0, fair_chips_per_round = 10000, total_rounds = 3, champion_coins = 8000, champion_shards = 20, champion_shells = 15, champion_tier_points = 120, icon_id = "icons/tournament-v1/tournament-cup-emblem" },
                    new() { id = "cup_fortune_grand", title = "新春招财大奖赛", subtitle = "报名 500 灵币 · 首次夺冠赠「灵海渔圣」称号", description = "第1轮灵珊瑚礁(4进2) → 第2轮玄渊深海(4进2) → 第3轮东海龙宫 Boss 决赛；零数值碾压！", entry_fee_coins = 500, fair_chips_per_round = 10000, total_rounds = 3, champion_coins = 20000, champion_shards = 45, champion_shells = 35, champion_tier_points = 250, icon_id = "icons/tournament-v1/tournament-cup-emblem", champion_cosmetic_id = "cos_title_fishing_sage" },
                    new() { id = "cup_dragon_master", title = "东海龙王大师杯", subtitle = "报名 1,500 灵币 · 高额段位积分与龙宫大奖", description = "高手 3 轮淘汰晋级赛（玄渊深海 → 东海龙宫 → 龙王巅峰决战），止步亦有保底返奖！", entry_fee_coins = 1500, fair_chips_per_round = 12000, total_rounds = 3, champion_coins = 50000, champion_shards = 80, champion_shells = 60, champion_tier_points = 400, icon_id = "icons/tournament-v1/tournament-cup-emblem", champion_cosmetic_id = "cos_title_fishing_sage" },
                },
                tiers = new List<TournamentTierSpecDto>
                {
                    new() { tier = 0, name = "灵海新秀", required_points = 0, reward_coins = 0, reward_shards = 0 },
                    new() { tier = 1, name = "碧波钓客", required_points = 150, reward_coins = 3000, reward_shards = 10 },
                    new() { tier = 2, name = "蓬莱捕手", required_points = 400, reward_coins = 6000, reward_shards = 20 },
                    new() { tier = 3, name = "四海宗师", required_points = 800, reward_coins = 12000, reward_shards = 35 },
                    new() { tier = 4, name = "龙宫魁首", required_points = 1500, reward_coins = 25000, reward_shards = 60 },
                    new() { tier = 5, name = "灵海渔圣", required_points = 2600, reward_coins = 50000, reward_shards = 100, reward_cosmetic_id = "cos_title_fishing_sage" },
                },
            };
        }
    }
}

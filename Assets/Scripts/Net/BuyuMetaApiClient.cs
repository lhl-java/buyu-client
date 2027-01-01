using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using UnityEngine;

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

    [Serializable]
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
    public sealed class ChannelComplianceDto
    {
        public string channel_mode = "standard";
        public bool allow_iap = true;
        public bool allow_gifting = true;
        public bool allow_voluntary_ad = true;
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
        public bool trial_supported;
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

    [Serializable]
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
    public sealed class TravelPassBookDto
    {
        public string id;
        public int volume_number;
        public string title;
        public string subtitle;
        public string icon_id;
        public long deluxe_price_jade;
        public string price_display;
        public uint max_xp;
        public int combat_bonus;
        public bool never_expires;
        public string legacy_entitlement;
        public List<TravelPassTierDto> tiers = new();
    }

    [Serializable]
    public sealed class TravelPassBookStateDto
    {
        public string book_id;
        public uint xp;
        public uint max_xp;
        public bool deluxe_owned;
        public bool is_active;
        public List<int> free_claimed = new();
        public List<int> deluxe_claimed = new();
    }

    [Serializable]
    public sealed class ActiveCosmeticTrialDto
    {
        public string cosmetic_id;
        public string slot;
        public long expires_at_ms;
    }

    [Serializable]
    public sealed class LightCardPlanDto
    {
        public string id;
        public string title;
        public string description;
        public int duration_days;
        public long price_jade;
        public string price_display;
        public long instant_bonus_jade;
        public string instant_cosmetic_id;
        public int weekly_free_trials;
        public int combat_bonus;
        public bool zero_daily_check_in;
        public string icon_id;
    }

    [Serializable]
    public sealed class SeasonalChoiceBoxDto
    {
        public string id;
        public string title;
        public string description;
        public string icon_id;
        public string currency;
        public long original_price;
        public long price;
        public int limit_count;
        public long start_time_ms;
        public long end_time_ms;
        public int combat_bonus;
        public List<string> choice_ids = new();
    }

    [Serializable]
    public sealed class TableCelebrationItemDto
    {
        public string id;
        public string title;
        public string description;
        public string icon_id;
        public long price_jade;
        public long teammate_packet_coins;
        public string banner_text;
        public int combat_bonus;
    }

    [Serializable]
    public sealed class VoluntaryAdPlacementSpecDto
    {
        public string placement_id;
        public string title;
        public string description;
        public string reward_text;
        public bool needs_target;
    }

    [Serializable]
    public sealed class WeeklyTideSpecDto
    {
        public uint affix_id;
        public string element;
        public string title;
        public string positive_desc;
        public string challenge_desc;
        public string build_hint;
    }

    [Serializable]
    public sealed class SeaSealSpecDto
    {
        public uint seal_id;
        public string title;
        public string tag;
        public string description;
        public string resonance_desc;
        public string icon_id;
    }

    [Serializable]
    public sealed class RotationModeSpecDto
    {
        public uint mode_id;
        public uint week_slot;
        public string title;
        public string subtitle;
        public string description;
        public string icon_id;
        public bool is_featured;
    }

    [Serializable]
    public sealed class GameplayRotationCatalogDto
    {
        public uint active_tide_affix_id;
        public uint active_rotation_mode;
        public ulong next_weekly_switch_ms;
        public string fair_rule_note;
        public List<WeeklyTideSpecDto> weekly_tides = new();
        public List<SeaSealSpecDto> sea_seals = new();
        public List<RotationModeSpecDto> rotation_modes = new();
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
        public bool shares_for_table;
    }

    [Serializable]
    public sealed class CodexMilestoneSpecDto
    {
        public int target_species;
        public string title;
        public string description;
        public string cosmetic_id;
        public string icon_id;
        public long reward_coins;
        public uint reward_shells;
        public int combat_bonus; // Hard constraint: ALWAYS 0
    }

    [Serializable]
    public sealed class MonetizationCatalogDto
    {
        public EthicalPolicyDto policy;
        public ChannelComplianceDto compliance = new();
        public long server_time_ms;
        public List<CosmeticItemDto> cosmetics = new();
        public List<CosmeticBundleDto> bundles = new();
        public List<TravelPassTierDto> travel_pass = new();
        public List<TravelPassBookDto> travel_pass_books = new();
        public List<LightCardPlanDto> light_cards = new();
        public List<SeasonalChoiceBoxDto> choice_boxes = new();
        public List<TableCelebrationItemDto> table_celebrations = new();
        public List<VoluntaryAdPlacementSpecDto> voluntary_ad_placements = new();
        public List<EntitlementOfferDto> entitlements = new();
        public List<CodexMilestoneSpecDto> codex_milestones = new();
        public int voluntary_ad_daily_cap = 5;
        public int voluntary_ad_weekly_cap = 35;
        public long celebration_weekly_recv_cap = 12000;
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

    [Serializable]
    public sealed class RoguePerkDto
    {
        public string id;
        public string title;
        public string tag;
        public string desc;
    }

    [Serializable]
    public sealed class RoguePickResponse
    {
        public int code;
        public string error;
        public string message;
        public RoguePerkDto picked;
        public List<string> active_perks = new();
    }

    [Serializable]
    public sealed class LaserFireResultDto
    {
        public ulong room_id;
        public uint seat_index;
        public float aim_angle_deg;
        public int swept_count;
        public long total_coins;
        public long player_coins;
        public List<ulong> fish_ids = new();
    }

    [Serializable]
    public sealed class LaserFireResponse
    {
        public int code;
        public string error;
        public LaserFireResultDto result;
    }

    [Serializable]
    public sealed class BonusEggActionResultDto
    {
        public string action;
        public int egg_index;
        public bool won;
        public int stage;
        public long accumulated_coins;
        public long final_payout;
        public long player_coins;
        public bool finished;
        public string message;
    }

    [Serializable]
    public sealed class PveWorkshopTemplateDto
    {
        public string code;
        public string title;
        public ulong creator_id;
        public string creator_name;
        public uint sea_zone = 2;
        public string bot_personality = "tactical_coop";
        public float tide_pace_mult = 1.15f;
        public float boss_rage_mult = 1.10f;
        public float super_weapon_mult = 1.20f;
        public bool enable_free_llm_advisor = true;
        public string fun_mutator = "none";

        public static List<PveWorkshopTemplateDto> CreateBuiltInDefaults() => new()
        {
            new() { code = "WK8L2P", title = "卧龙军师·快慢双脑智斗局", creator_name = "官方精选工坊", sea_zone = 2, bot_personality = "tactical_coop", tide_pace_mult = 1.15f, boss_rage_mult = 1.10f, super_weapon_mult = 1.20f, enable_free_llm_advisor = true },
            new() { code = "WK9B4M", title = "满屏锦鲤·超武连环爽局", creator_name = "主播整活精选", sea_zone = 2, bot_personality = "balanced", tide_pace_mult = 1.35f, boss_rage_mult = 1.00f, super_weapon_mult = 1.55f, enable_free_llm_advisor = true, fun_mutator = "giant_golden_koi" },
            new() { code = "WK3Z7R", title = "东海怒涛·高频弹反斩龙局", creator_name = "硬核挑战工坊", sea_zone = 4, bot_personality = "aggressive_boss", tide_pace_mult = 1.20f, boss_rage_mult = 1.45f, super_weapon_mult = 1.25f, enable_free_llm_advisor = true, fun_mutator = "double_vortex" },
        };
    }

    [Serializable]
    public sealed class FreeLlmProviderStatusDto
    {
        public string id;
        public bool enabled;
        public bool has_key_or_local;
        public string resolved_model;
        public bool cooling_down;
        public string last_error;
    }

    [Serializable]
    public sealed class WorkshopListResponse
    {
        public int code;
        public string error;
        public List<PveWorkshopTemplateDto> templates = new();
    }

    [Serializable]
    public sealed class WorkshopSaveResponse
    {
        public int code;
        public string error;
        public string message;
        public string template_code;
        public PveWorkshopTemplateDto template;
    }

    [Serializable]
    public sealed class FreeLlmStatusResponse
    {
        public int code;
        public List<FreeLlmProviderStatusDto> providers = new();
    }

    [Serializable]
    public sealed class SixCharJoinResponse
    {
        public int code;
        public string error;
        public string share_kind;
        public string message;
        public ulong room_id;
        public string room_code;
        public uint sea_zone;
        public uint seat_index;
        public int duration_sec;
        public string duel_challenger;
        public long duel_target_score;
        public string battle_host;
        public uint battle_tcp_port;
        public uint battle_ws_port;
        public bool battle_ws_tls;
        public string ticket_payload;
        public string ticket_signature;
        public long ticket_deadline_sec;
    }

    [Serializable]
    public sealed class CoopUltimateResultDto
    {
        public ulong room_id;
        public uint trigger_seat;
        public string partner_summary;
        public int swept_fish_count;
        public uint boss_armor_damage;
        public long total_bonus_coins;
        public string highlight_title;
        public List<ulong> swept_fish_ids = new();
    }

    [Serializable]
    public sealed class CoopUltimateResponse
    {
        public int code;
        public string error;
        public string message;
        public CoopUltimateResultDto result;
    }

    [Serializable]
    public sealed class BlitzSettleResultDto
    {
        public ulong room_id;
        public long final_score;
        public long target_score;
        public bool beat_challenger;
        public string challenger_name;
        public long leisure_reward_coins;
        public string duel_code;
        public long seed;
        public string summary_headline;
    }

    [Serializable]
    public sealed class BlitzSettleResponse
    {
        public int code;
        public string error;
        public string duel_code;
        public BlitzSettleResultDto result;
        public List<string> expired_match_trials = new();
        public PlayerProfileDto profile;
    }

    [Serializable]
    public sealed class BundleQuoteDto
    {
        public string bundle_id;
        public string title;
        public string currency;
        public int discount_pct;
        public long original_total;
        public long missing_orig_total;
        public long quoted_price;
        public string quote_signature;
    }

    [Serializable]
    public sealed class BundleQuoteResponse
    {
        public int code;
        public string error;
        public BundleQuoteDto quote;
    }

    [Serializable]
    public sealed class BonusEggActionResponse
    {
        public int code;
        public string error;
        public BonusEggActionResultDto result;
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
        public int relief_claims_this_week;
        public List<int> codex_milestones_claimed = new();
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
        public int voluntary_ad_claims_this_week;
        public string active_travel_pass_id = "pass_spring_fortune";
        public Dictionary<string, uint> travel_pass_book_xp = new();
        public Dictionary<string, List<int>> travel_pass_book_free_claimed = new();
        public Dictionary<string, List<int>> travel_pass_book_deluxe_claimed = new();
        public Dictionary<string, bool> travel_pass_book_deluxe_owned = new();
        public List<TravelPassBookStateDto> travel_pass_book_list = new();
        public List<string> cosmetic_trial_used = new();
        public Dictionary<string, long> active_cosmetic_trials = new();
        public List<ActiveCosmeticTrialDto> active_trial_list = new();
        public long light_card_expires_at_ms;
        public int light_card_trial_used;
        public Dictionary<string, int> choice_box_bought = new();
        public long celebration_recv_coins_week;
        public uint equipped_sea_seal = 1;
        public uint tournament_points;
        public int tournament_tier;
        public string tournament_tier_name = "灵海新秀";
        public uint tournament_wins;
        public uint tournament_played;
        public uint best_tournament_round;
        public List<string> match_trial_used = new();
        public List<EquippedCosmeticEntryDto> active_match_trial_list = new();
        public List<string> last_expired_match_trials = new();
        public ulong revoked_gift_bitmap;
        public bool tutorial_completed;
        public bool tutorial_skipped;
        public uint tutorial_step;
        public string preferred_theme = "dao_q";
        public string preferred_orientation = "landscape";
    }

    public sealed class MetaProfileResponse
    {
        public int code;
        public string error;
        public string message;
        public ulong player_id;
        public string session_token;
        public bool ad_skipped;
        public long granted_coins;
        public int remaining_today;
        public int remaining_this_week;
        public long expires_at_ms;
        public string gift_id;
        public ulong red_packet_id;
        public PlayerProfileDto profile;
        public List<ShopItemDto> shop;
        public MonetizationCatalogDto monetization;
        public TournamentCatalogDto tournament;
        public GameplayRotationCatalogDto rotation;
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
        // All channel DTOs use public fields. Keep uint64 IDs and dictionary keys typed;
        // round-tripping them through a JavaScript number would lose precision.
#if BUYU_PACKAGED_WEBGL
        private static T ReadResponse<T>(byte[] bytes) => BuyuWebJson.Decode<T>(bytes);
        internal static List<RoguePerkDto> ReadOptions(JsonElement? value) =>
            value.HasValue ? BuyuWebJson.Decode<List<RoguePerkDto>>(value.Value) : null;
#else
        private static T ReadResponse<T>(byte[] bytes) => JsonSerializer.Deserialize<T>(bytes, WireOptions);
        internal static List<RoguePerkDto> ReadOptions(JsonElement? value) => value?.Deserialize<List<RoguePerkDto>>(WireOptions);
        internal static readonly JsonSerializerOptions WireOptions = new()
        {
            IncludeFields = true,
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString
        };

#endif
        private readonly string _baseUrl;

        public BuyuMetaApiClient(string baseUrl)
        {
            _baseUrl = baseUrl.TrimEnd('/');
        }

        public IEnumerator Login(ulong playerId, string displayName, uint portraitIndex, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post<MetaProfileResponse>("/api/player/login", new { player_id = playerId, display_name = displayName, portrait_index = portraitIndex }, resp =>
            {
                // Server-issued identity: the token (not the body player_id) decides who we are on every later call.
                if (resp != null && resp.code == 0 && !string.IsNullOrEmpty(resp.session_token))
                    BuyuSessionAuth.Save(resp.player_id, resp.session_token);
                onOk?.Invoke(resp);
            }, onError);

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
            => Get($"/api/ranking?tab={Uri.EscapeDataString(tab ?? "coins")}", onOk, onError);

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

        public IEnumerator StartCosmeticTrial(ulong playerId, string cosmeticId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/start-trial", new { player_id = playerId, cosmetic_id = cosmeticId }, onOk, onError);

        public IEnumerator SelectActiveTravelPass(ulong playerId, string bookId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/select-pass", new { player_id = playerId, book_id = bookId }, onOk, onError);

        public IEnumerator UnlockTravelPassBook(ulong playerId, string bookId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/unlock-pass-book", new { player_id = playerId, book_id = bookId, client_request_id = NewClientRequestId("pass", playerId, bookId) }, onOk, onError);

        public IEnumerator ClaimTravelPass(ulong playerId, int tier, bool deluxe, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/claim-pass", new { player_id = playerId, tier, deluxe }, onOk, onError);

        public IEnumerator ClaimTravelPassBook(ulong playerId, string bookId, int tier, bool deluxe, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/claim-pass", new { player_id = playerId, book_id = bookId, tier, deluxe }, onOk, onError);

        public IEnumerator BuyLightCard(ulong playerId, string planId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/buy-light-card", new { player_id = playerId, plan_id = planId, client_request_id = NewClientRequestId("lc", playerId, planId) }, onOk, onError);

        public IEnumerator BuyChoiceBox(ulong playerId, string boxId, int chosenIndex, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/buy-choice-box", new { player_id = playerId, box_id = boxId, chosen_index = chosenIndex, client_request_id = NewClientRequestId("cb", playerId, $"{boxId}_{chosenIndex}") }, onOk, onError);

        public IEnumerator TriggerTableCelebration(ulong playerId, ulong roomId, string celebrationId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/table-celebrate", new { player_id = playerId, room_id = roomId, celebration_id = celebrationId }, onOk, onError);

        public IEnumerator SetRoomSharedTheme(ulong playerId, ulong roomId, string themeId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/fishing/room-theme", new { player_id = playerId, room_id = roomId, theme_id = themeId ?? string.Empty }, onOk, onError);

        public IEnumerator ClaimCodexMilestone(ulong playerId, int targetSpecies, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/encyclopedia/milestone", new { player_id = playerId, target_species = targetSpecies }, onOk, onError);

        public IEnumerator ClaimVoluntaryAdReward(ulong playerId, string placement, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/voluntary-ad-reward", new { player_id = playerId, placement = placement ?? "harbor_bonus" }, onOk, onError);

        public IEnumerator ClaimVoluntaryAdPlacement(ulong playerId, string placement, string targetId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/voluntary-ad-reward", new { player_id = playerId, placement = placement ?? "harbor_bonus", target_id = targetId ?? string.Empty }, onOk, onError);

        public IEnumerator UnlockEntitlement(ulong playerId, string entitlementId, string platformChannel, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/unlock-entitlement", new { player_id = playerId, entitlement_id = entitlementId, platform_channel = platformChannel, client_request_id = NewClientRequestId("ent", playerId, entitlementId) }, onOk, onError);

        private static string NewClientRequestId(string prefix, ulong playerId, string target)
            => $"{prefix}_{playerId}_{target}_{Guid.NewGuid():N}";

        public IEnumerator EquipSeaSeal(ulong playerId, uint sealId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/player/sea-seal", new { player_id = playerId, seal_id = sealId }, onOk, onError);

        public IEnumerator GetTournamentCatalog(Action<TournamentCatalogResponse> onOk, Action<string> onError)
            => Get("/api/tournament/catalog", onOk, onError);

        public IEnumerator JoinTournament(ulong playerId, string displayName, uint portraitIndex, string cupId, Action<TournamentJoinResponse> onOk, Action<string> onError)
            => Post("/api/tournament/join", new { player_id = playerId, display_name = displayName, portrait_index = portraitIndex, cup_id = cupId }, onOk, onError);

        private IEnumerator Get<T>(string path, Action<T> onOk, Action<string> onError)
        {
            var req = new BuyuHttp();
            yield return req.Api(_baseUrl + path);
            if (req.Error != null)
            {
                onError?.Invoke(req.Error);
                yield break;
            }
            try
            {
                onOk?.Invoke(ReadResponse<T>(req.Data));
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex.Message);
            }
        }

        public IEnumerator FireDragonLaser(ulong roomId, ulong playerId, float aimAngleDeg, Action<LaserFireResponse> onOk, Action<string> onError)
            => Post("/api/fishing/super-weapon/fire", new { room_id = roomId, player_id = playerId, aim_angle_deg = aimAngleDeg }, onOk, onError);

        public IEnumerator PickRoguePerk(ulong roomId, ulong playerId, string perkId, Action<RoguePickResponse> onOk, Action<string> onError)
            => Post("/api/fishing/rogue-pick", new { room_id = roomId, player_id = playerId, perk_id = perkId }, onOk, onError);

        public IEnumerator ActBonusEggGame(ulong roomId, ulong playerId, string action, int eggIndex, Action<BonusEggActionResponse> onOk, Action<string> onError)
            => Post("/api/fishing/bonus-game/action", new { room_id = roomId, player_id = playerId, action, egg_index = eggIndex }, onOk, onError);

        public IEnumerator ListWorkshopTemplates(Action<WorkshopListResponse> onOk, Action<string> onError)
            => Get("/api/workshop/templates", onOk, onError);

        public IEnumerator SaveWorkshopTemplate(ulong playerId, string displayName, PveWorkshopTemplateDto tpl, Action<WorkshopSaveResponse> onOk, Action<string> onError)
            => Post("/api/workshop/save", new
            {
                player_id = playerId,
                display_name = displayName,
                title = tpl.title,
                sea_zone = tpl.sea_zone,
                bot_personality = tpl.bot_personality,
                tide_pace_mult = tpl.tide_pace_mult,
                boss_rage_mult = tpl.boss_rage_mult,
                super_weapon_mult = tpl.super_weapon_mult,
                enable_free_llm_advisor = tpl.enable_free_llm_advisor,
                fun_mutator = tpl.fun_mutator,
            }, onOk, onError);

        public IEnumerator GetFreeLlmStatus(Action<FreeLlmStatusResponse> onOk, Action<string> onError)
            => Get("/api/llm/status", onOk, onError);

        public IEnumerator PreviewShare(ulong playerId, string shareCode, Action<SixCharJoinResponse> onOk, Action<string> onError)
            => Post("/api/fishing/preview-code", new { player_id = playerId, share_code = shareCode }, onOk, onError);

        public IEnumerator JoinBySixCharCode(ulong playerId, string displayName, uint portraitIndex, string shareCode, Action<SixCharJoinResponse> onOk, Action<string> onError)
            => Post("/api/fishing/join-code", new { player_id = playerId, display_name = displayName, portrait_index = portraitIndex, share_code = shareCode }, onOk, onError);

        public IEnumerator TriggerCoopUltimate(ulong roomId, ulong playerId, Action<CoopUltimateResponse> onOk, Action<string> onError)
            => Post("/api/fishing/coop-ultimate", new { room_id = roomId, player_id = playerId }, onOk, onError);

        public IEnumerator StartBlitz90s(ulong playerId, string displayName, uint portraitIndex, uint seaZone, string duelCode, Action<SixCharJoinResponse> onOk, Action<string> onError)
            => Post("/api/fishing/blitz/start", new { player_id = playerId, display_name = displayName, portrait_index = portraitIndex, sea_zone = seaZone, duel_code = duelCode ?? string.Empty }, onOk, onError);

        public IEnumerator SettleBlitz90s(ulong roomId, ulong playerId, Action<BlitzSettleResponse> onOk, Action<string> onError)
            => Post("/api/fishing/blitz/settle", new { room_id = roomId, player_id = playerId }, onOk, onError);

        public IEnumerator StartMatchTrial(ulong playerId, string cosmeticId, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/start-match-trial", new { player_id = playerId, cosmetic_id = cosmeticId }, onOk, onError);

        public IEnumerator GetBundleQuote(ulong playerId, string bundleId, Action<BundleQuoteResponse> onOk, Action<string> onError)
            => Get($"/api/monetization/bundle-quote?player_id={playerId}&bundle_id={Uri.EscapeDataString(bundleId ?? string.Empty)}", onOk, onError);

        public IEnumerator BuyCosmeticBundleWithQuote(ulong playerId, string bundleId, long expectedPrice, string quoteSignature, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/monetization/buy-bundle", new { player_id = playerId, bundle_id = bundleId, expected_price = expectedPrice, quote_signature = quoteSignature ?? string.Empty }, onOk, onError);

        public IEnumerator UpdateTutorialAndPrefs(ulong playerId, string action, uint step, string theme, string orientation, Action<MetaProfileResponse> onOk, Action<string> onError)
            => Post("/api/player/tutorial", new { player_id = playerId, action, step, theme = theme ?? string.Empty, orientation = orientation ?? string.Empty }, onOk, onError);

        private IEnumerator Post<T>(string path, object bodyObj, Action<T> onOk, Action<string> onError)
        {
#if BUYU_PACKAGED_WEBGL
            byte[] bytes = BuyuWebJson.Encode(bodyObj);
#else
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(bodyObj, bodyObj.GetType(), WireOptions);
#endif
            var req = new BuyuHttp();
            yield return req.Api(_baseUrl + path, bytes);
            if (req.Error != null)
            {
                onError?.Invoke(req.Error);
                yield break;
            }
            try
            {
                onOk?.Invoke(ReadResponse<T>(req.Data));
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
                    new() { id = "cos_frame_fortune_gold", slot = "frame", title = "招财金元宝头像框", description = "道家 Q 版新春招财祥云元宝头像框，大厅与渔桌同步展示", icon_id = "ui/monetization-v1/fortune-portrait-frame", currency = "jade", price = 60, stat_bonus = "0 数值加成（纯外观）", trial_supported = true },
                    new() { id = "cos_room_spring_banquet", slot = "room_theme", title = "新春聚宝海宴 · 同桌共享主题", description = "一人拥有进入任意 4 人渔桌，全桌道友共享新春招财氛围！", icon_id = "icons/multiplayer-v3/table-red-packet", currency = "jade", price = 120, stat_bonus = "0 数值加成（全桌共享视觉）", shared_for_table = true, trial_supported = true },
                    new() { id = "cos_bubble_spring_lantern", slot = "chat_bubble", title = "新春花灯聊天气泡", description = "渔桌快捷战术表情与同桌喊话自带福灯招财装饰", icon_id = "icons/multiplayer-v3/table-red-packet", currency = "shells", price = 25, stat_bonus = "0 数值加成（纯外观）", trial_supported = true },
                    new() { id = "cos_title_fortune_master", slot = "title", title = "限定称号 · 八方来财", description = "仙港名片与渔桌名牌旁展示「八方来财」祥瑞称号", icon_id = "icons/multiplayer-v3/fishing-race-crown", currency = "shells", price = 30, stat_bonus = "0 数值加成（纯外观）", badge_text = "八方来财", trial_supported = true },
                    new() { id = "cos_trail_gold_jade", slot = "cannon_aura", title = "玉金流光炮台光环", description = "炮台底座流转青玉暖金瑞气，不影响任何捕获数值", icon_id = "icons/cannon-skin", currency = "jade", price = 90, combat_bonus = 0, stat_bonus = "0 数值加成（纯外观）", trial_supported = true },
                    new() { id = "cos_sword_ruyi_staff", slot = "sword_skin", title = "大招换肤 · 齐天金箍棒", description = "释放免费贯海仙剑时化作金焰金箍棒满屏弹射，全桌可见（0 数值）", icon_id = "characters/classics-v1/sun-wukong-portrait", currency = "jade", price = 120, stat_bonus = "0 数值加成（全桌可见大招皮肤）", trial_supported = true },
                    new() { id = "cos_sword_fire_spear", slot = "sword_skin", title = "大招换肤 · 哪吒火尖枪", description = "释放贯海仙剑时化作赤红火尖枪穿海爆燃，全桌可见（0 数值）", icon_id = "characters/classics-v2/ne-zha-portrait", currency = "jade", price = 120, stat_bonus = "0 数值加成（全桌可见大招皮肤）", trial_supported = true },
                    new() { id = "cos_sword_green_dragon", slot = "sword_skin", title = "大招换肤 · 青龙偃月刀", description = "释放贯海仙剑时化作青玉偃月刀破浪斩海，全桌可见（0 数值）", icon_id = "characters/classics-v1/guan-yu-portrait", currency = "jade", price = 120, stat_bonus = "0 数值加成（全桌可见大招皮肤）", trial_supported = true },
                    new() { id = "cos_fx_gold_ingot_rain", slot = "bullet_fx", title = "招财元宝雨 · 弹道与爆金套件", description = "暖金拖尾与满屏元宝雨爆金视觉反馈（0 数值）", icon_id = "icons/multiplayer-v3/table-red-packet", currency = "jade", price = 90, stat_bonus = "0 数值加成（弹道与爆金特效）", trial_supported = true },
                    new() { id = "cos_mvp_dragon_slayer", slot = "mvp_banner", title = "斩龙荣耀 · 全桌结算横幅", description = "斩龙或夺冠时全桌展示专属金龙横幅与战报框（0 数值）", icon_id = "ui/spring-festival-v1/celebration-banner", currency = "jade", price = 80, stat_bonus = "0 数值加成（全桌播报排面）", trial_supported = true },
                    new() { id = "cos_voice_spring_festive", slot = "voice_pack", title = "名著拜年整活表情语音包", description = "渔桌快捷喊话升级为名著招财金句（0 数值）", icon_id = "icons/multiplayer-v3/fishing-race-crown", currency = "shells", price = 40, stat_bonus = "0 数值加成（同桌社交整活）", trial_supported = true },
                    new() { id = "cos_sfx_guzheng_gold", slot = "sfx_pack", title = "脆玉古筝 · 招财爆金音效包", description = "清脆玉佩古筝＋喜庆锣鼓爆金韵律（0 数值）", icon_id = "icons/pearl", currency = "jade", price = 60, stat_bonus = "0 数值加成（爽感打击音效）", trial_supported = true },
                    new() { id = "cos_room_dragon_palace_feast", slot = "room_theme", title = "东海龙宫盛宴 · 全桌共享主题", description = "一人拥有带全桌免费好友共享龙宫华灯氛围（0 数值）", icon_id = "scenes/scene-palace", currency = "jade", price = 150, stat_bonus = "0 数值加成（全桌共享视觉）", shared_for_table = true, trial_supported = true },
                    new() { id = "cos_pet_default_xuangui", slot = "companion_pet", title = "灵汐小玄龟 · 默认陪伴灵宠", description = "全员免费赠送的 0 数值默认伴宠！同屏驻守炮台喝彩，单人局对等协同触发四海龙魂合击阵", icon_id = "themes/shared/pet-xuangui", currency = "jade", price = 0, stat_bonus = "0 数值加成（全员免费默认伴宠）", trial_supported = false },
                    new() { id = "cos_pet_fortune_koi", slot = "companion_pet", title = "锦鲤团团 · 招财陪伴灵宠", description = "破冰人气 0 数值伴宠：炮台侧畔吐金泡欢呼、结算卡全程同框（支持 1 局免费试带）", icon_id = "themes/shared/pet-fortune-koi", currency = "jade", price = 60, stat_bonus = "0 数值加成（纯外观陪伴灵宠）", trial_supported = true },
                    new() { id = "cos_pet_jade_qilin", slot = "companion_pet", title = "青玉小瑞麟 · 仙海陪伴灵宠", description = "祥瑞 0 数值伴宠：Boss 破绽昂首助威、满屏合击踏云喝彩（支持 1 局免费试带）", icon_id = "themes/shared/pet-jade-qilin", currency = "jade", price = 168, stat_bonus = "0 数值加成（纯外观陪伴灵宠）", trial_supported = true },
                    new() { id = "cos_pet_crystal_kun", slot = "companion_pet", title = "琉璃幻海鲲 · 伴宠", description = "深海琉璃珊瑚风 0 数值伴宠：晶莹流光鳍翼随连击律动（支持 1 局免费试带）", icon_id = "themes/shared/pet-crystal-kun", currency = "jade", price = 228, stat_bonus = "0 数值加成（纯外观陪伴灵宠）", trial_supported = true },
                },
                bundles = new List<CosmeticBundleDto>
                {
                    new() { id = "bundle_companion_pets_85", title = "仙海灵宠团圆礼盒（8.5 折缺口补齐）", description = "一次集齐锦鲤团团、青玉小瑞麟、琉璃幻海鲲 3 只 0 数值伴宠；已拥有单品自动按 8.5 折扣减差价！", icon_id = "themes/shared/pet-fortune-koi", currency = "jade", original_price = 456, bundle_price = 387, discount_pct = 15, combat_bonus = 0, cosmetic_ids = new List<string> { "cos_pet_fortune_koi", "cos_pet_jade_qilin", "cos_pet_crystal_kun" } },
                    new() { id = "bundle_spring_fortune_set", title = "新春招财全套外观组合包（8折）", description = "招财头像框 + 全桌共享「新春聚宝海宴」主题 + 玉金光环；已拥有单品自动折减，0 数值加成！", icon_id = "icons/gift", currency = "jade", original_price = 270, bundle_price = 216, discount_pct = 20, combat_bonus = 0, cosmetic_ids = new List<string> { "cos_frame_fortune_gold", "cos_room_spring_banquet", "cos_trail_gold_jade" } },
                    new() { id = "bundle_social_joy_pack", title = "同桌欢聚祥瑞装饰包（8折）", description = "新春花灯聊天气泡 + 限定称号「八方来财」；已拥有单品自动扣减，0 数值加成！", icon_id = "icons/multiplayer-v3/table-red-packet", currency = "shells", original_price = 55, bundle_price = 44, discount_pct = 20, combat_bonus = 0, cosmetic_ids = new List<string> { "cos_bubble_spring_lantern", "cos_title_fortune_master" } },
                    new() { id = "bundle_sword_master_pack", title = "三界神兵大招换肤组合包（8折）", description = "一次集齐金箍棒 + 火尖枪 + 青龙偃月刀三款大招换肤；已拥有自动折减，0 数值！", icon_id = "characters/classics-v1/sun-wukong-portrait", currency = "jade", original_price = 360, bundle_price = 288, discount_pct = 20, combat_bonus = 0, cosmetic_ids = new List<string> { "cos_sword_ruyi_staff", "cos_sword_fire_spear", "cos_sword_green_dragon" } },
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
                light_cards = new List<LightCardPlanDto>
                {
                    new() { id = "light_card_monthly", title = "仙渔轻享月卡 · 30 天（零每日打卡）", description = "开卡一次直赠 60 灵玉 + 每周 3 次全衣柜 1 小时随心试穿 + 开黑房主自选主题（0 数值）", duration_days = 30, price_jade = 150, price_display = "150 灵玉 / ¥15", instant_bonus_jade = 60, weekly_free_trials = 3, zero_daily_check_in = true, icon_id = "icons/monetization-v1/ad-free-card" },
                    new() { id = "light_card_quarterly", title = "仙渔轻享季卡 · 90 天（省 70 灵玉）", description = "开卡一次直赠 180 灵玉 + 每周 3 次随心试穿 + 永久称号（叠加至 180 天，0 数值）", duration_days = 90, price_jade = 380, price_display = "380 灵玉 / ¥38", instant_bonus_jade = 180, weekly_free_trials = 3, zero_daily_check_in = true, icon_id = "icons/monetization-v1/travel-pass-emblem" },
                },
                choice_boxes = new List<SeasonalChoiceBoxDto>
                {
                    new() { id = "choice_spring_four_select", title = "新春纯外观四选一自选匣（7.3折）", description = "任选 1 款高曝光纯外观直接入库（金箍棒/火尖枪/元宝雨/斩龙横幅，0 数值）", icon_id = "icons/multiplayer-v3/table-red-packet", currency = "jade", original_price = 120, price = 88, limit_count = 2, choice_ids = new List<string> { "cos_sword_ruyi_staff", "cos_sword_fire_spear", "cos_fx_gold_ingot_rain", "cos_mvp_dragon_slayer" } },
                },
                table_celebrations = new List<TableCelebrationItemDto>
                {
                    new() { id = "cel_sky_lantern", title = "天海祈福灵灯（全桌特效+红包）", description = "全桌放飞祈福天灯，同桌各领 +300 绑定灵币喜气红包", icon_id = "icons/multiplayer-v3/table-red-packet", price_jade = 20, teammate_packet_coins = 300, banner_text = "放飞【天海祈福灵灯】，邀全桌道友共沾福气！" },
                    new() { id = "cel_fortune_fireworks", title = "财神元宝烟花（全桌特效+红包）", description = "全桌绽放新春财神烟花，同桌各领 +800 绑定灵币喜气红包", icon_id = "ui/spring-festival-v1/celebration-banner", price_jade = 50, teammate_packet_coins = 800, banner_text = "燃放【新春财神烟花】，请全桌道友抢招财红包！" },
                    new() { id = "cel_immortal_tea", title = "仙港请茶席（全桌豪礼+红包）", description = "请全桌喝爆金仙茶，同桌各领 +1,000 绑定灵币喜气红包", icon_id = "icons/pearl", price_jade = 60, teammate_packet_coins = 1000, banner_text = "摆开【仙港招财茶席】，请全桌道友共饮爆金茶！" },
                },
                entitlements = new List<EntitlementOfferDto>
                {
                    new() { id = "ad_free_forever", tier_scope = "minigame_web", title = "永久免广告特权卡", description = "小游戏/网页端一次性买断：永久跳过全部 3 类自愿激励视频广告，直接秒领福礼与试穿（永无强制插屏）！", price_display = "¥18 一次性永久", icon_id = "icons/monetization-v1/ad-free-card", never_expires = true, grant_bonus_jade = 60, skips_rewarded_ad = true },
                    new() { id = "travel_pass_deluxe", tier_scope = "all_platform", title = "永不过期 · 游历手记第 1 卷典藏轨", description = "一次解锁永久有效、绝不赛季清零逼肝！随时上线打几把即可逐步领满外观。", price_display = "¥12 永不过期", icon_id = "icons/monetization-v1/travel-pass-emblem", never_expires = true },
                    new() { id = "dlc_spring_palace_pack", tier_scope = "pc_console_dlc", title = "新春招财海宴扩展包 (PC/主机 DLC)", description = "买断端内容 DLC：立即解锁全桌共享春节主题 + 招财头像框 + 180 灵玉（0 数值加成）。", price_display = "¥15 内容 DLC", icon_id = "icons/gift", never_expires = true, grant_bonus_jade = 180, shares_for_table = true },
                    new() { id = "dlc_host_party_pack", tier_scope = "pc_console_dlc", title = "东海开黑支持者典藏包 · 一人买断全桌同游 (Steam/PC DLC)", description = "房主拥有即可带 3 位免费好友共享「东海龙宫盛宴」主题，并赠金箍棒大招皮肤 + 斩龙横幅 + 240 灵玉（0 数值）。", price_display = "¥28 支持者 DLC", icon_id = "scenes/scene-palace", never_expires = true, grant_bonus_jade = 240, shares_for_table = true },
                },
                codex_milestones = new List<CodexMilestoneSpecDto>
                {
                    new() { target_species = 12, title = "图鉴 12 种 · 灵海博物客", description = "发现 12 种灵鱼免费领永久称号「灵海博物客」（0 数值）", cosmetic_id = "cos_title_fish_scholar", icon_id = "icons/book", reward_coins = 6000, reward_shells = 15 },
                    new() { target_species = 24, title = "图鉴 24 种 · 珊瑚御海框", description = "发现 24 种灵鱼免费领永久头像框「珊瑚御海框」（0 数值）", cosmetic_id = "cos_frame_coral_collector", icon_id = "icons/pearl", reward_coins = 15000, reward_shells = 30 },
                    new() { target_species = 36, title = "全图鉴 36 种 · 四海图鉴宗师", description = "集齐 36 种灵鱼免费领永久称号「四海图鉴宗师」（0 数值）", cosmetic_id = "cos_title_sea_encyclopedia", icon_id = "icons/achievement", reward_coins = 36000, reward_shells = 60 },
                },
                voluntary_ad_daily_cap = 5,
                voluntary_ad_weekly_cap = 35,
                celebration_weekly_recv_cap = 12000,
            };
        }

        public static GameplayRotationCatalogDto CreateOfflineRotationCatalog()
        {
            return new GameplayRotationCatalogDto
            {
                active_tide_affix_id = 1,
                active_rotation_mode = 1,
                fair_rule_note = "全免费单槽海印 4 选 1 随时切换（0 氪 0 洗练 0 升星）；每周一 05:00 自动轮换五行潮汐与奇趣玩法。",
                weekly_tides = new List<WeeklyTideSpecDto>
                {
                    new() { affix_id = 1, element = "金", title = "金潮 · 锋芒周", positive_desc = "攻击破绽 Boss 与金鱼王收益 +20%，Boss 伤害 +15%", challenge_desc = "Boss 开局附带 12% 金甲护盾", build_hint = "推荐：破甲海印 + 关羽" },
                    new() { affix_id = 2, element = "木", title = "木潮 · 聚宝周", positive_desc = "全桌悬赏与阵营羁绊收益 +25%，聚鱼/护持返还 30% 灵币", challenge_desc = "Boss 狂暴召唤精英护航", build_hint = "推荐：聚气/招财海印" },
                    new() { affix_id = 3, element = "水", title = "水潮 · 玄冰周", positive_desc = "冰封/激流强化 +25%，全仙法灵币耗费 -20%", challenge_desc = "鱼群游速小幅提升", build_hint = "推荐：连锁海印 + 诸葛亮" },
                    new() { affix_id = 4, element = "火", title = "火潮 · 狂暴周", positive_desc = "仙气蓄力 +30%，紫电连锁与灵爆收益 +20%", challenge_desc = "Boss 60% 血提前狂暴", build_hint = "推荐：聚气海印 + 哪吒/悟空" },
                    new() { affix_id = 5, element = "土", title = "土潮 · 反震周", positive_desc = "护持反震彩金翻倍（×200%）并额外 +20 仙气", challenge_desc = "Boss 反击更频密", build_hint = "推荐：聚气海印 + 鲁智深/武松" },
                },
                sea_seals = new List<SeaSealSpecDto>
                {
                    new() { seal_id = 1, title = "破甲海印", tag = "斩王爆发", description = "对海域 Boss 基础伤害 +12%（免费切换）", resonance_desc = "追踪锁定或贯海仙剑命中 Boss 额外 +15%", icon_id = "icons/cannon" },
                    new() { seal_id = 2, title = "聚气海印", tag = "反震狂暴", description = "护持或挡下 Boss 反击返还 35% 费用并 +18 仙气", resonance_desc = "一键护持反震极速点燃狂暴并打出破绽", icon_id = "icons/skill" },
                    new() { seal_id = 3, title = "连锁海印", tag = "冰雷连携", description = "雷网与紫电连锁收益 +15%", resonance_desc = "冰封期间释放雷网自动延长冰封 1.5 秒", icon_id = "icons/thunder" },
                    new() { seal_id = 4, title = "招财海印", tag = "省弹聚宝", description = "命中悬赏鱼或 ≥20 倍鱼返还 20% 当发炮弹费", resonance_desc = "持久高倍拉满不心疼", icon_id = "icons/coin-pouch" },
                },
                rotation_modes = new List<RotationModeSpecDto>
                {
                    new() { mode_id = 1, week_slot = 1, title = "万炮同源 · 克隆狂欢", subtitle = "10 秒暗投选炮+急律仙法", description = "全桌统一镜像炮台，胜出仙法耗费减半，保留全部纯外观！", icon_id = "icons/cannon-skin", is_featured = true },
                    new() { mode_id = 2, week_slot = 2, title = "阴阳潮汐 · 倍率易势", subtitle = "每 30 秒阳潮小鱼 2× / 阴潮 Boss 2×", description = "节奏紧凑爽快，随时切目标吃满双倍！", icon_id = "icons/shell" },
                    new() { mode_id = 3, week_slot = 3, title = "灵鲤护航 · 协作守卫", subtitle = "4 人纯合作护送金鲤", description = "用冰封与一键护持保护招财金鲤顶住 3 波反击，全桌发分红！", icon_id = "icons/pearl" },
                    new() { mode_id = 4, week_slot = 4, title = "三界灵脉 · 阵营争锋", subtitle = "三国 / 水浒 / 西游实时占领灵脉", description = "按护法名将自动归队，捕鱼共赢全服灵脉荣誉！", icon_id = "icons/rank" },
                },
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

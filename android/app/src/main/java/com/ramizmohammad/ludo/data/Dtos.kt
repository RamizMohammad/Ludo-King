package com.ramizmohammad.ludo.data

import kotlinx.serialization.SerialName
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.JsonObject

@Serializable
data class GuestLoginBody(
    @SerialName("device_id") val deviceId: String,
    @SerialName("display_name") val displayName: String? = null,
)

@Serializable
data class CredentialsBody(val username: String, val password: String)

@Serializable
data class ProfileUpdateBody(
    @SerialName("display_name") val displayName: String? = null,
    @SerialName("avatar_color") val avatarColor: String? = null,
)

@Serializable
data class UserDto(
    val id: Int,
    val username: String? = null,
    @SerialName("display_name") val displayName: String,
    @SerialName("avatar_color") val avatarColor: String = "blue",
    @SerialName("friend_code") val friendCode: String = "",
    val coins: Int = 0,
    val xp: Int = 0,
    val level: Int = 1,
    @SerialName("xp_in_level") val xpInLevel: Int = 0,
    @SerialName("xp_for_next") val xpForNext: Int = 250,
    val games: Int = 0,
    val wins: Int = 0,
    @SerialName("win_rate") val winRate: Double = 0.0,
    val captures: Int = 0,
    @SerialName("best_streak") val bestStreak: Int = 0,
    val achievements: List<String> = emptyList(),
    val equipped: Map<String, String> = emptyMap(),
)

@Serializable
data class AuthDto(val token: String, val user: UserDto)

@Serializable
data class DailyDto(
    val day: Int,
    val amount: Int,
    val claimable: Boolean,
    val schedule: List<Int> = emptyList(),
    @SerialName("spin_available") val spinAvailable: Boolean = false,
)

@Serializable
data class QuestDto(
    val title: String,
    val progress: Int,
    val target: Int,
    val reward: Int,
    val claimable: Boolean,
    val claimed: Boolean = false,
)

@Serializable
data class WeeklyDto(
    val rank: Int? = null,
    val points: Int = 0,
    @SerialName("top_percent") val topPercent: Int? = null,
)

@Serializable
data class InviteDto(
    val code: String,
    @SerialName("from_id") val fromId: Int,
    @SerialName("from_name") val fromName: String,
    val mode: String = "classic",
    @SerialName("entry_coins") val entryCoins: Int = 0,
)

@Serializable
data class HomeDto(
    val user: UserDto,
    @SerialName("online_count") val onlineCount: Int = 0,
    val daily: DailyDto,
    val quest: QuestDto,
    val weekly: WeeklyDto = WeeklyDto(),
    val invites: List<InviteDto> = emptyList(),
    @SerialName("current_room") val currentRoom: String? = null,
)

@Serializable
data class MatchHistoryDto(
    @SerialName("match_id") val matchId: Int,
    val rank: Int,
    val players: Int,
    val mode: String,
    val kind: String,
    @SerialName("coins_delta") val coinsDelta: Int,
    @SerialName("xp_gained") val xpGained: Int,
    @SerialName("finished_at") val finishedAt: String? = null,
)

@Serializable
data class AchievementDto(val id: String, val name: String, val description: String, val earned: Boolean)

@Serializable
data class LeaderEntryDto(
    val rank: Int,
    @SerialName("user_id") val userId: Int,
    val name: String,
    @SerialName("avatar_color") val avatarColor: String = "blue",
    val level: Int = 1,
    val points: Int = 0,
    val wins: Int = 0,
    @SerialName("win_rate") val winRate: Double = 0.0,
)

@Serializable
data class LeaderboardDto(
    val scope: String,
    val period: String,
    val entries: List<LeaderEntryDto> = emptyList(),
    val me: LeaderEntryDto? = null,
)

@Serializable
data class FriendDto(
    @SerialName("user_id") val userId: Int,
    val name: String,
    @SerialName("avatar_color") val avatarColor: String = "blue",
    val level: Int = 1,
    val status: String = "offline",
)

@Serializable
data class FriendsDto(
    @SerialName("friend_code") val friendCode: String,
    val friends: List<FriendDto> = emptyList(),
    val incoming: List<FriendDto> = emptyList(),
    val outgoing: List<FriendDto> = emptyList(),
)

@Serializable
data class FriendRequestBody(@SerialName("friend_code") val friendCode: String)

@Serializable
data class StatusDto(val status: String)

@Serializable
data class RoomSettingsDto(
    @SerialName("max_players") val maxPlayers: Int = 4,
    val mode: String = "classic",
    @SerialName("tokens_per_player") val tokensPerPlayer: Int = 4,
    @SerialName("entry_coins") val entryCoins: Int = 0,
)

@Serializable
data class SeatDto(
    val name: String,
    @SerialName("avatar_color") val avatarColor: String = "blue",
    @SerialName("user_id") val userId: Int? = null,
    @SerialName("is_bot") val isBot: Boolean = false,
    val connected: Boolean = false,
    val auto: Boolean = false,
    val left: Boolean = false,
)

@Serializable
data class RoomDto(
    val code: String,
    val kind: String,
    @SerialName("host_id") val hostId: Int,
    val status: String,
    val settings: RoomSettingsDto,
    val seats: List<SeatDto> = emptyList(),
    val pot: Int = 0,
)

@Serializable
data class StoreItemDto(
    val id: String,
    val slot: String,
    val name: String,
    val description: String,
    val price: Int,
    val owned: Boolean,
    val equipped: Boolean,
)

@Serializable
data class ClaimDto(val amount: Int, val coins: Int, val day: Int? = null)

@Serializable
data class SpinDto(val amount: Int, val index: Int, val prizes: List<Int>, val coins: Int)

// ------------------------------------------------------------ live match

@Serializable
data class GamePlayerDto(
    val color: String,
    val name: String,
    val tokens: List<Int>,
    @SerialName("user_id") val userId: Int? = null,
    @SerialName("is_bot") val isBot: Boolean = false,
    val rank: Int? = null,
    val captures: Int = 0,
    val home: Int = 0,
)

@Serializable
data class GameDto(
    val mode: String,
    @SerialName("tokens_per_player") val tokensPerPlayer: Int,
    val players: List<GamePlayerDto>,
    val current: Int,
    val phase: String,
    val dice: Int? = null,
    @SerialName("valid_moves") val validMoves: List<Int> = emptyList(),
)

@Serializable
data class ResultDto(
    val seat: Int,
    val name: String,
    val color: String,
    @SerialName("user_id") val userId: Int? = null,
    @SerialName("is_bot") val isBot: Boolean = false,
    val rank: Int? = null,
    @SerialName("coins_delta") val coinsDelta: Int = 0,
    @SerialName("xp_gained") val xpGained: Int = 0,
    val captures: Int = 0,
)

/** Every message the server sends on the match socket. Unused fields stay null. */
@Serializable
data class ServerMessage(
    val type: String,
    val room: RoomDto? = null,
    val game: GameDto? = null,
    val events: List<JsonObject> = emptyList(),
    @SerialName("deadline_ms") val deadlineMs: Long? = null,
    @SerialName("server_time_ms") val serverTimeMs: Long? = null,
    val results: List<ResultDto>? = null,
    val seat: Int? = null,
    val emoji: String? = null,
    val message: String? = null,
)

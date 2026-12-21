package com.ramizmohammad.ludo.data

import retrofit2.http.Body
import retrofit2.http.DELETE
import retrofit2.http.GET
import retrofit2.http.PATCH
import retrofit2.http.POST
import retrofit2.http.Path
import retrofit2.http.Query

interface LudoApi {
    @POST("auth/guest") suspend fun guest(@Body body: GuestLoginBody): AuthDto
    @POST("auth/register") suspend fun register(@Body body: CredentialsBody): UserDto
    @POST("auth/login") suspend fun login(@Body body: CredentialsBody): AuthDto

    @GET("home") suspend fun home(): HomeDto
    @GET("me") suspend fun me(): UserDto
    @PATCH("me") suspend fun updateMe(@Body body: ProfileUpdateBody): UserDto
    @GET("me/matches") suspend fun matches(@Query("limit") limit: Int = 20): List<MatchHistoryDto>
    @GET("achievements") suspend fun achievements(): List<AchievementDto>

    @GET("leaderboard")
    suspend fun leaderboard(@Query("scope") scope: String, @Query("period") period: String): LeaderboardDto

    @GET("friends") suspend fun friends(): FriendsDto
    @POST("friends/requests") suspend fun addFriend(@Body body: FriendRequestBody): StatusDto
    @POST("friends/{id}/accept") suspend fun acceptFriend(@Path("id") id: Int): StatusDto
    @DELETE("friends/{id}") suspend fun removeFriend(@Path("id") id: Int): StatusDto

    @GET("reactions") suspend fun reactions(): List<String>
    @POST("rooms") suspend fun createRoom(@Body body: RoomSettingsDto): RoomDto
    @POST("matchmaking/quick") suspend fun quickMatch(@Body body: RoomSettingsDto): RoomDto
    @GET("rooms/{code}") suspend fun room(@Path("code") code: String): RoomDto
    @POST("rooms/{code}/join") suspend fun joinRoom(@Path("code") code: String): RoomDto
    @POST("rooms/{code}/leave") suspend fun leaveRoom(@Path("code") code: String): StatusDto
    @POST("rooms/{code}/invite/{friendId}")
    suspend fun invite(@Path("code") code: String, @Path("friendId") friendId: Int): StatusDto

    @GET("store/items") suspend fun storeItems(): List<StoreItemDto>
    @POST("store/items/{id}/buy") suspend fun buy(@Path("id") id: String): UserDto
    @POST("store/items/{id}/equip") suspend fun equip(@Path("id") id: String): UserDto

    @POST("rewards/daily/claim") suspend fun claimDaily(): ClaimDto
    @POST("rewards/spin") suspend fun spin(): SpinDto
    @POST("rewards/quest/claim") suspend fun claimQuest(): ClaimDto
}

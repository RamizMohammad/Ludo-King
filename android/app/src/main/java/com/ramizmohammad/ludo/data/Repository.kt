package com.ramizmohammad.ludo.data

import com.ramizmohammad.ludo.BuildConfig
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.serialization.json.Json
import kotlinx.serialization.json.JsonArray
import kotlinx.serialization.json.JsonObject
import kotlinx.serialization.json.JsonPrimitive
import kotlinx.serialization.json.contentOrNull
import kotlinx.serialization.json.jsonObject
import kotlinx.serialization.json.jsonPrimitive
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.OkHttpClient
import retrofit2.HttpException
import retrofit2.Retrofit
import retrofit2.converter.kotlinx.serialization.asConverterFactory
import java.io.IOException
import java.util.concurrent.TimeUnit

class ApiError(message: String, val code: Int? = null) : Exception(message)

val LudoJson = Json {
    ignoreUnknownKeys = true
    explicitNulls = false
    encodeDefaults = true
}

/** All server calls go through here. Errors come back as readable messages. */
class Repository(private val session: Session) {
    val baseUrl: String = BuildConfig.API_BASE_URL.let { if (it.endsWith("/")) it else "$it/" }

    val http: OkHttpClient = OkHttpClient.Builder()
        .connectTimeout(10, TimeUnit.SECONDS)
        .readTimeout(15, TimeUnit.SECONDS)
        .pingInterval(20, TimeUnit.SECONDS)
        .addInterceptor { chain ->
            val token = session.token
            val request = if (token != null) {
                chain.request().newBuilder().header("Authorization", "Bearer $token").build()
            } else chain.request()
            chain.proceed(request)
        }
        .build()

    val api: LudoApi = Retrofit.Builder()
        .baseUrl(baseUrl)
        .client(http)
        .addConverterFactory(LudoJson.asConverterFactory("application/json".toMediaType()))
        .build()
        .create(LudoApi::class.java)

    private val _user = MutableStateFlow<UserDto?>(null)
    /** The signed-in player, kept fresh so coins update everywhere. */
    val user: StateFlow<UserDto?> = _user.asStateFlow()

    private val _online = MutableStateFlow(false)
    val online: StateFlow<Boolean> = _online.asStateFlow()

    fun setUser(user: UserDto) {
        _user.value = user
    }

    fun setCoins(coins: Int) {
        _user.value = _user.value?.copy(coins = coins)
    }

    suspend fun <T> call(block: suspend LudoApi.() -> T): Result<T> = try {
        val value = api.block()
        _online.value = true
        Result.success(value)
    } catch (e: HttpException) {
        _online.value = true
        Result.failure(ApiError(readDetail(e), e.code()))
    } catch (e: IOException) {
        _online.value = false
        Result.failure(ApiError("Can't reach the game server. Check your connection."))
    }

    private fun readDetail(e: HttpException): String {
        val body = runCatching { e.response()?.errorBody()?.string() }.getOrNull()
        val parsed = runCatching { LudoJson.parseToJsonElement(body ?: "").jsonObject["detail"] }.getOrNull()
        return when (parsed) {
            is JsonPrimitive -> parsed.contentOrNull
            is JsonArray -> (parsed.firstOrNull() as? JsonObject)?.get("msg")?.jsonPrimitive?.contentOrNull
            else -> null
        } ?: "Something went wrong (${e.code()})"
    }

    /** Signs in with the saved token, or as a guest with this install's id. */
    suspend fun signIn(): Result<UserDto> {
        session.load()
        if (session.token != null) {
            val me = call { me() }
            me.onSuccess { setUser(it); return me }
            val err = me.exceptionOrNull() as? ApiError
            if (err?.code != 401) return me
            session.clearAuth()
        }
        val name = session.current().localName.takeIf { it != "You" }
        val deviceId = session.deviceId()
        val auth = call { guest(GuestLoginBody(deviceId, name)) }.getOrElse { return Result.failure(it) }
        return Result.success(remember(auth))
    }

    suspend fun loginWithPassword(username: String, password: String): Result<UserDto> {
        val auth = call { login(CredentialsBody(username, password)) }.getOrElse { return Result.failure(it) }
        return Result.success(remember(auth))
    }

    private suspend fun remember(auth: AuthDto): UserDto {
        session.saveAuth(auth.token, auth.user.id)
        setUser(auth.user)
        return auth.user
    }

    suspend fun refreshUser(): Result<UserDto> = call { me() }.onSuccess { setUser(it) }

    fun socketUrl(code: String): String {
        val ws = baseUrl.replaceFirst("https://", "wss://").replaceFirst("http://", "ws://")
        return "${ws}ws/rooms/$code?token=${session.token.orEmpty()}"
    }

    val myId: Int? get() = session.userId
}

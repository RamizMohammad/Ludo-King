package com.ramizmohammad.ludo.data

import android.content.Context
import androidx.datastore.preferences.core.Preferences
import androidx.datastore.preferences.core.booleanPreferencesKey
import androidx.datastore.preferences.core.edit
import androidx.datastore.preferences.core.intPreferencesKey
import androidx.datastore.preferences.core.stringPreferencesKey
import androidx.datastore.preferences.preferencesDataStore
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.map
import java.util.UUID

private val Context.dataStore by preferencesDataStore(name = "ludo_session")

data class Prefs(
    val onboarded: Boolean = false,
    val sound: Boolean = true,
    val vibration: Boolean = true,
    val localName: String = "You",
    val offlineGames: Int = 0,
    val offlineWins: Int = 0,
)

/** Stores the sign-in token, install id and settings on the phone. */
class Session(private val context: Context) {
    private object Keys {
        val token = stringPreferencesKey("token")
        val userId = intPreferencesKey("user_id")
        val deviceId = stringPreferencesKey("device_id")
        val onboarded = booleanPreferencesKey("onboarded")
        val sound = booleanPreferencesKey("sound")
        val vibration = booleanPreferencesKey("vibration")
        val localName = stringPreferencesKey("local_name")
        val offlineGames = intPreferencesKey("offline_games")
        val offlineWins = intPreferencesKey("offline_wins")
    }

    /** Kept in memory for the HTTP client; loaded once at start-up. */
    @Volatile
    var token: String? = null
        private set

    @Volatile
    var userId: Int? = null
        private set

    val prefs: Flow<Prefs> = context.dataStore.data.map { it.toPrefs() }

    private fun Preferences.toPrefs() = Prefs(
        onboarded = this[Keys.onboarded] ?: false,
        sound = this[Keys.sound] ?: true,
        vibration = this[Keys.vibration] ?: true,
        localName = this[Keys.localName] ?: "You",
        offlineGames = this[Keys.offlineGames] ?: 0,
        offlineWins = this[Keys.offlineWins] ?: 0,
    )

    suspend fun load() {
        val p = context.dataStore.data.first()
        token = p[Keys.token]
        userId = p[Keys.userId]
    }

    suspend fun current(): Prefs = context.dataStore.data.first().toPrefs()

    suspend fun deviceId(): String {
        val existing = context.dataStore.data.first()[Keys.deviceId]
        if (existing != null) return existing
        val fresh = UUID.randomUUID().toString()
        context.dataStore.edit { it[Keys.deviceId] = fresh }
        return fresh
    }

    suspend fun saveAuth(token: String, userId: Int) {
        this.token = token
        this.userId = userId
        context.dataStore.edit {
            it[Keys.token] = token
            it[Keys.userId] = userId
        }
    }

    suspend fun clearAuth() {
        token = null
        userId = null
        context.dataStore.edit {
            it.remove(Keys.token)
            it.remove(Keys.userId)
        }
    }

    suspend fun setOnboarded() = context.dataStore.edit { it[Keys.onboarded] = true }
    suspend fun setSound(on: Boolean) = context.dataStore.edit { it[Keys.sound] = on }
    suspend fun setVibration(on: Boolean) = context.dataStore.edit { it[Keys.vibration] = on }
    suspend fun setLocalName(name: String) = context.dataStore.edit { it[Keys.localName] = name }

    suspend fun recordOfflineGame(won: Boolean) = context.dataStore.edit {
        it[Keys.offlineGames] = (it[Keys.offlineGames] ?: 0) + 1
        if (won) it[Keys.offlineWins] = (it[Keys.offlineWins] ?: 0) + 1
    }
}

package com.ramizmohammad.ludo.game

import android.media.AudioManager
import android.media.ToneGenerator

/** Short beeps for dice, moves and captures. No audio files needed. */
class Feedback {
    private val tones: ToneGenerator? = runCatching { ToneGenerator(AudioManager.STREAM_MUSIC, 55) }.getOrNull()

    fun dice() = play(ToneGenerator.TONE_PROP_BEEP, 60)
    fun step() = play(ToneGenerator.TONE_CDMA_PIP, 40)
    fun capture() = play(ToneGenerator.TONE_PROP_BEEP2, 160)
    fun home() = play(ToneGenerator.TONE_PROP_ACK, 200)
    fun win() = play(ToneGenerator.TONE_CDMA_CALL_SIGNAL_ISDN_PING_RING, 400)

    private fun play(tone: Int, ms: Int) {
        runCatching { tones?.startTone(tone, ms) }
    }

    fun release() {
        runCatching { tones?.release() }
    }
}

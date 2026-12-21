package com.ramizmohammad.ludo.engine

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test
import kotlin.random.Random

class RulesTest {
    private fun twoPlayer(mode: Mode = Mode.CLASSIC, tokens: Int = 4) =
        GameState.new(listOf("G", "B"), GameConfig(mode, tokens), first = 0)

    @Test fun boardGeometry() {
        assertEquals(52, Board.TRACK.size)
        assertEquals(52, Board.TRACK.toSet().size)
        assertEquals(Board.Cell(6, 1), Board.startCell(LudoColor.RED))
        assertEquals(Board.Cell(1, 8), Board.startCell(LudoColor.GREEN))
        assertEquals(Board.Cell(8, 13), Board.startCell(LudoColor.YELLOW))
        assertEquals(Board.Cell(13, 6), Board.startCell(LudoColor.BLUE))
        // each track step moves to a neighbouring cell (diagonal only at the corners of the cross)
        for (i in Board.TRACK.indices) {
            val a = Board.TRACK[i]
            val b = Board.TRACK[(i + 1) % 52]
            assertTrue("step $i", maxOf(Math.abs(a.row - b.row), Math.abs(a.col - b.col)) == 1)
        }
        // the square before each home column is next to its first cell
        for (c in LudoColor.entries) {
            val last = Board.TRACK[(c.startIndex + LAST_TRACK_PROGRESS) % 52]
            val first = Board.homeColumn(c).first()
            assertEquals(1, Math.abs(last.row - first.row) + Math.abs(last.col - first.col))
        }
        assertEquals(1, Board.turnsToBottomLeft(LudoColor.YELLOW))
        assertEquals(0, Board.turnsToBottomLeft(LudoColor.BLUE))
        assertEquals(Board.Point(14.5f, 0.5f), Board.rotate(Board.Point(0.5f, 0.5f), 1))
    }

    @Test fun absoluteIndexWraps() {
        assertEquals(0, absoluteIndex(LudoColor.BLUE, 13))
        assertNull(absoluteIndex(LudoColor.RED, 51))
    }

    @Test fun needSixToLeaveBase() {
        val g = twoPlayer()
        g.roll(3)
        assertEquals(1, g.current)
        g.roll(6)
        assertEquals(listOf(0, 1, 2, 3), g.validMoves)
        g.move(0)
        assertEquals(0, g.players[1].tokens[0])
        assertEquals(1, g.current)
        assertEquals(Phase.ROLL, g.phase)
    }

    @Test fun threeSixesEndTurn() {
        val g = twoPlayer()
        g.players[0].tokens[0] = 10
        g.roll(6); g.move(0)
        g.roll(6); g.move(0)
        g.roll(6)
        assertEquals(1, g.current)
    }

    @Test fun captureSendsHome() {
        val g = twoPlayer()
        g.players[1].tokens[0] = 2
        g.players[0].tokens[0] = 25
        g.roll(3)
        val moved = g.move(0).first() as GameEvent.Moved
        assertEquals(listOf(Capture(1, 0)), moved.captured)
        assertEquals(BASE, g.players[1].tokens[0])
        assertEquals(0, g.current)
    }

    @Test fun safeSquareProtects() {
        val g = twoPlayer()
        g.players[1].tokens[0] = 8
        g.players[0].tokens[0] = 31
        g.roll(3)
        g.move(0)
        assertEquals(8, g.players[1].tokens[0])
    }

    @Test fun exactRollToFinish() {
        val g = twoPlayer(tokens = 2)
        g.players[0].tokens[0] = 54
        g.players[0].tokens[1] = FINISH
        g.roll(3)
        assertEquals(1, g.current)
        g.current = 0
        g.roll(2)
        g.move(0)
        assertTrue(g.isOver)
        assertEquals(1, g.players[0].rank)
        assertEquals(2, g.players[1].rank)
    }

    @Test fun masterModeNeedsCapture() {
        val g = twoPlayer(Mode.MASTER)
        g.players[0].tokens[0] = 48
        g.roll(4)
        assertEquals(1, g.current)
    }

    @Test fun randomBotGamesFinish() {
        repeat(30) { seed ->
            val rnd = Random(seed)
            val n = listOf(2, 3, 4).random(rnd)
            val g = GameState.new(List(n) { "P$it" }, bots = List(n) { true }, random = rnd)
            g.players.forEach { it.botLevel = BotLevel.entries.random(rnd) }
            var steps = 0
            while (!g.isOver) {
                g.autoPlay(rnd)
                steps++
                assertTrue(steps < 20000)
            }
            assertEquals((1..n).toList(), g.players.map { it.rank!! }.sorted())
        }
    }
}

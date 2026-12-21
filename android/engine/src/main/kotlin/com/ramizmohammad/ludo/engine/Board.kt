package com.ramizmohammad.ludo.engine

/**
 * Geometry of the 15x15 board, in cell units. A cell (row, col) has its
 * centre at (col + 0.5, row + 0.5). Red's yard is top-left, green top-right,
 * yellow bottom-right and blue bottom-left (as in the Stitch design).
 */
object Board {
    const val SIZE = 15

    data class Cell(val row: Int, val col: Int)
    data class Point(val x: Float, val y: Float)

    /** The 52 track squares clockwise, starting at red's start square. */
    val TRACK: List<Cell> = buildList {
        for (c in 1..5) add(Cell(6, c))          // 0..4
        for (r in 5 downTo 0) add(Cell(r, 6))    // 5..10
        add(Cell(0, 7))                           // 11
        for (r in 0..5) add(Cell(r, 8))          // 12..17
        for (c in 9..14) add(Cell(6, c))         // 18..23
        add(Cell(7, 14))                          // 24
        for (c in 14 downTo 9) add(Cell(8, c))   // 25..30
        for (r in 9..14) add(Cell(r, 8))         // 31..36
        add(Cell(14, 7))                          // 37
        for (r in 14 downTo 9) add(Cell(r, 6))   // 38..43
        for (c in 5 downTo 0) add(Cell(8, c))    // 44..49
        add(Cell(7, 0))                           // 50
        add(Cell(6, 0))                           // 51
    }

    /** Home column cells for progress 51..55. */
    fun homeColumn(color: LudoColor): List<Cell> = when (color) {
        LudoColor.RED -> (1..5).map { Cell(7, it) }
        LudoColor.GREEN -> (1..5).map { Cell(it, 7) }
        LudoColor.YELLOW -> (13 downTo 9).map { Cell(7, it) }
        LudoColor.BLUE -> (13 downTo 9).map { Cell(it, 7) }
    }

    /** Top-left cell of the colour's 6x6 yard. */
    fun yardOrigin(color: LudoColor): Cell = when (color) {
        LudoColor.RED -> Cell(0, 0)
        LudoColor.GREEN -> Cell(0, 9)
        LudoColor.YELLOW -> Cell(9, 9)
        LudoColor.BLUE -> Cell(9, 0)
    }

    fun startCell(color: LudoColor): Cell = TRACK[color.startIndex]

    /** Screen corner of each yard, clockwise from top-left: 0 TL, 1 TR, 2 BR, 3 BL. */
    fun corner(color: LudoColor): Int = when (color) {
        LudoColor.RED -> 0
        LudoColor.GREEN -> 1
        LudoColor.YELLOW -> 2
        LudoColor.BLUE -> 3
    }

    /** Quarter turns clockwise that put [color]'s yard at the bottom-left. */
    fun turnsToBottomLeft(color: LudoColor): Int = Math.floorMod(3 - corner(color), 4)

    fun center(cell: Cell) = Point(cell.col + 0.5f, cell.row + 0.5f)

    /** Where a token sits, in cell units (before any board rotation). */
    fun tokenPoint(color: LudoColor, progress: Int, tokenIndex: Int): Point {
        if (progress == BASE) {
            val o = yardOrigin(color)
            val dx = if (tokenIndex % 2 == 0) 2f else 4f
            val dy = if (tokenIndex < 2) 2f else 4f
            return Point(o.col + dx, o.row + dy)
        }
        if (progress in 0..LAST_TRACK_PROGRESS) {
            return center(TRACK[(color.startIndex + progress) % TRACK_LENGTH])
        }
        if (progress in 51..55) return center(homeColumn(color)[progress - 51])
        // Finished: inside the colour's triangle in the centre.
        val spread = (tokenIndex - 1.5f) * 0.32f
        return when (color) {
            LudoColor.RED -> Point(6.85f, 7.5f + spread)
            LudoColor.GREEN -> Point(7.5f + spread, 6.85f)
            LudoColor.YELLOW -> Point(8.15f, 7.5f + spread)
            LudoColor.BLUE -> Point(7.5f + spread, 8.15f)
        }
    }

    /** Points a token passes through when moving from one progress to another (for hop animation). */
    fun path(color: LudoColor, from: Int, to: Int, tokenIndex: Int): List<Point> {
        if (to <= from || from == BASE) return listOf(tokenPoint(color, to, tokenIndex))
        return ((from + 1)..to).map { tokenPoint(color, it, tokenIndex) }
    }

    fun rotate(p: Point, quarterTurnsClockwise: Int): Point {
        var x = p.x
        var y = p.y
        repeat(Math.floorMod(quarterTurnsClockwise, 4)) {
            val nx = SIZE - y
            val ny = x
            x = nx
            y = ny
        }
        return Point(x, y)
    }
}

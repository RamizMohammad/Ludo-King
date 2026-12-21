// Geometry of the 15x15 board, in cell units with y pointing down.
// A cell (row, col) has its centre at (col + 0.5, row + 0.5).
// Red's yard is top-left, green top-right, yellow bottom-right, blue bottom-left.
using System.Collections.Generic;
using Ludo.Engine;
using UnityEngine;

namespace Ludo
{
    public struct Cell
    {
        public int Row, Col;
        public Cell(int row, int col) { Row = row; Col = col; }
    }

    public static class BoardGeometry
    {
        public const int Size = 15;

        /// <summary>The 52 track squares clockwise, starting at red's start square.</summary>
        public static readonly Cell[] Track = BuildTrack();

        static Cell[] BuildTrack()
        {
            var t = new List<Cell>();
            for (int c = 1; c <= 5; c++) t.Add(new Cell(6, c));        // 0..4
            for (int r = 5; r >= 0; r--) t.Add(new Cell(r, 6));        // 5..10
            t.Add(new Cell(0, 7));                                      // 11
            for (int r = 0; r <= 5; r++) t.Add(new Cell(r, 8));        // 12..17
            for (int c = 9; c <= 14; c++) t.Add(new Cell(6, c));       // 18..23
            t.Add(new Cell(7, 14));                                     // 24
            for (int c = 14; c >= 9; c--) t.Add(new Cell(8, c));       // 25..30
            for (int r = 9; r <= 14; r++) t.Add(new Cell(r, 8));       // 31..36
            t.Add(new Cell(14, 7));                                     // 37
            for (int r = 14; r >= 9; r--) t.Add(new Cell(r, 6));       // 38..43
            for (int c = 5; c >= 0; c--) t.Add(new Cell(8, c));        // 44..49
            t.Add(new Cell(7, 0));                                      // 50
            t.Add(new Cell(6, 0));                                      // 51
            return t.ToArray();
        }

        /// <summary>Home column cells for progress 51..55.</summary>
        public static Cell HomeColumn(PlayerColor color, int i)
        {
            switch (color)
            {
                case PlayerColor.Red: return new Cell(7, 1 + i);
                case PlayerColor.Green: return new Cell(1 + i, 7);
                case PlayerColor.Yellow: return new Cell(7, 13 - i);
                default: return new Cell(13 - i, 7);
            }
        }

        /// <summary>Top-left cell of the colour's 6x6 yard.</summary>
        public static Cell YardOrigin(PlayerColor color)
        {
            switch (color)
            {
                case PlayerColor.Red: return new Cell(0, 0);
                case PlayerColor.Green: return new Cell(0, 9);
                case PlayerColor.Yellow: return new Cell(9, 9);
                default: return new Cell(9, 0);
            }
        }

        public static Cell StartCell(PlayerColor color) => Track[Rules.StartIndex(color)];

        /// <summary>Corner of each yard, clockwise from top-left: 0 TL, 1 TR, 2 BR, 3 BL.</summary>
        public static int Corner(PlayerColor color) => (int)color;

        /// <summary>Quarter turns clockwise that put the colour's yard at the bottom-left.</summary>
        public static int TurnsToBottomLeft(PlayerColor color) => ((3 - Corner(color)) % 4 + 4) % 4;

        /// <summary>Screen corner (0 TL, 1 TR, 2 BR, 3 BL) where a colour ends up after rotating the board.</summary>
        public static int ScreenCorner(PlayerColor color, int turns) => (Corner(color) + turns) % 4;

        public static Vector2 Center(Cell c) => new Vector2(c.Col + 0.5f, c.Row + 0.5f);

        /// <summary>Where a token sits, in cell units (before any rotation).</summary>
        public static Vector2 TokenPoint(PlayerColor color, int progress, int tokenIndex)
        {
            if (progress == Rules.Base)
            {
                var o = YardOrigin(color);
                float dx = tokenIndex % 2 == 0 ? 2f : 4f;
                float dy = tokenIndex < 2 ? 2f : 4f;
                return new Vector2(o.Col + dx, o.Row + dy);
            }
            if (progress >= 0 && progress <= Rules.LastTrackProgress)
                return Center(Track[(Rules.StartIndex(color) + progress) % Rules.TrackLength]);
            if (progress >= 51 && progress <= 55)
                return Center(HomeColumn(color, progress - 51));
            float spread = (tokenIndex - 1.5f) * 0.32f;
            switch (color)
            {
                case PlayerColor.Red: return new Vector2(6.85f, 7.5f + spread);
                case PlayerColor.Green: return new Vector2(7.5f + spread, 6.85f);
                case PlayerColor.Yellow: return new Vector2(8.15f, 7.5f + spread);
                default: return new Vector2(7.5f + spread, 8.15f);
            }
        }

        /// <summary>Points a token passes through when it moves, one per square (for the hop animation).</summary>
        public static List<Vector2> Path(PlayerColor color, int from, int to, int tokenIndex)
        {
            var list = new List<Vector2>();
            if (from == Rules.Base || to <= from)
            {
                list.Add(TokenPoint(color, to, tokenIndex));
                return list;
            }
            for (int p = from + 1; p <= to; p++) list.Add(TokenPoint(color, p, tokenIndex));
            return list;
        }

        /// <summary>Key that tells whether two tokens share a square (for stacking).</summary>
        public static int SquareKey(PlayerColor color, int progress, int tokenIndex)
        {
            if (progress == Rules.Base) return 1000 + (int)color * 10 + tokenIndex;
            if (progress == Rules.Finish) return 2000 + (int)color;
            if (progress > Rules.LastTrackProgress) return 3000 + (int)color * 10 + progress - 51;
            return Rules.AbsoluteIndex(color, progress);
        }
    }
}

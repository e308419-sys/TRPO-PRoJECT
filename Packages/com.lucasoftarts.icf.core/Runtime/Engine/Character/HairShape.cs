// Copyright (c) 2026 Lucasoft Arts.
using System;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// A head-relative cell mask, used for hair, beards and ears: column c = 0 is the near (back) edge
    /// of the skull, c = headWidth - 1 its front edge; row r = 0 is the top of the skull. Cells may lie
    /// outside the skull (volume, long hair). Styles are built from a few procedural operations - cap,
    /// fringe, fall, volume, spikes - so every style adapts to any head size.
    /// </summary>
    public sealed class HairShape
    {
        private const int Pad = 6;
        private const int ExtraRows = 10;
        public readonly int HeadWidth;
        public readonly int HeadHeight;
        private readonly int _cols;
        private readonly int _rows;
        private readonly bool[] _cells;
        private readonly sbyte[] _shades;
        public HairShape(int headWidth, int headHeight)
        {
            HeadWidth = headWidth;
            HeadHeight = headHeight;
            _cols = headWidth + Pad * 2;
            _rows = headHeight + Pad + ExtraRows;
            _cells = new bool[_cols * _rows];
            _shades = new sbyte[_cols * _rows];
        }

        public int MinColumn => -Pad;
        public int MaxColumn => HeadWidth + Pad - 1;
        public int MinRow => -Pad;
        public int MaxRow => HeadHeight + ExtraRows - 1;

        private bool Index(int c, int r, out int index)
        {
            int gc = c + Pad, gr = r + Pad;
            index = gr * _cols + gc;
            return gc >= 0 && gr >= 0 && gc < _cols && gr < _rows;
        }

        public bool Has(int c, int r) => Index(c, r, out int i) && _cells[i];
        public void Add(int c, int r)
        {
            if (Index(c, r, out int i))
                _cells[i] = true;
        }

        public void Remove(int c, int r)
        {
            if (Index(c, r, out int i))
            {
                _cells[i] = false;
                _shades[i] = 0;
            }
        }

        /// <summary>Horizontal run on row r from c0 to c1 inclusive.</summary>
        public void Row(int r, int c0, int c1)
        {
            for (int c = Math.Min(c0, c1); c <= Math.Max(c0, c1); c++)
                Add(c, r);
        }

        /// <summary>Vertical run in column c from r0 to r1 inclusive.</summary>
        public void Column(int c, int r0, int r1)
        {
            for (int r = Math.Min(r0, r1); r <= Math.Max(r0, r1); r++)
                Add(c, r);
        }

        public int GetShade(int c, int r) => Index(c, r, out int i) ? _shades[i] : 0;
        public void SetShade(int c, int r, int shade)
        {
            if (Index(c, r, out int i) && _cells[i])
                _shades[i] = (sbyte)Math.Max(-2, Math.Min(2, shade));
        }

        /// <summary>Lowest filled row in column c, or int.MinValue when the column is empty.</summary>
        public int Bottom(int c)
        {
            for (int r = MaxRow; r >= MinRow; r--)
                if (Has(c, r))
                    return r;
            return int.MinValue;
        }

        /// <summary>Highest filled row in column c, or int.MaxValue when the column is empty.</summary>
        public int Top(int c)
        {
            for (int r = MinRow; r <= MaxRow; r++)
                if (Has(c, r))
                    return r;
            return int.MaxValue;
        }

        /// <summary>Stamps the cells onto the canvas. Rows inside the head use <paramref name = "inside"/>,
        /// rows below the chin use <paramref name = "below"/> (so long hair and beards can sit at another depth).
        /// The two row groups can be stamped separately to interleave them with other parts.</summary>
        public void Stamp(PartCanvas canvas, CharacterRig rig, PartId inside, PartId below, MaterialSlot material, bool stampInside = true, bool stampBelow = true)
        {
            for (int r = MinRow; r <= MaxRow; r++)
            {
                bool isBelow = r >= HeadHeight;
                if (isBelow ? !stampBelow : !stampInside)
                    continue;
                for (int c = MinColumn; c <= MaxColumn; c++)
                {
                    if (!Has(c, r))
                        continue;
                    var brush = new Brush(isBelow ? below : inside, material, GetShade(c, r), true);
                    canvas.Plot(rig.HeadX0 + c, rig.HeadY0 + r, brush);
                }
            }
        }
    }
}

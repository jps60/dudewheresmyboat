using System;
using System.Collections.Generic;

namespace DudeWheresMyBoat
{
    internal static class MapToggleLayout
    {
        internal static float RowSpacing(List<float> rows)
        {
            rows.Sort();
            float spacing = float.MaxValue;
            for (int i = 1; i < rows.Count; i++)
            {
                float gap = rows[i] - rows[i - 1];
                if (gap > 1f) spacing = Math.Min(spacing, gap);
            }
            return spacing == float.MaxValue ? 0 : spacing;
        }
    }
}

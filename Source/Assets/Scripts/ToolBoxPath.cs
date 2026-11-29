using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;



namespace CrazePath
{
    public class ToolBoxPath
    {
        public static int GetPathCountToWall(int index, int pathIndex, bool right = true)
        {
            DynamicRoad.Instance.GetSegment(index, out Segment segment, out int startIndex);

            char[] sowingRow = null;
            if (EndsWithTurn(segment.name))                                                     // W segmentach zakretow jest wyjatkowe kodowanie, oraz indeksy sowing i drogi nie sa tozsame
            {
                sowingRow = LevelPlanner.Instance.GetSowingRow(segment, 0);
            }
            else
            {
                for (; index - startIndex < 10; ++index)                                                // W segmentach Other moze wystapic specjalne kodowanie
                {
                    sowingRow = LevelPlanner.Instance.GetSowingRow(segment, index - startIndex);

                    if (sowingRow != null && sowingRow.Any(element => element != 'w'))
                        break;
                }
                if (index - startIndex == 10)
                    sowingRow = LevelPlanner.Instance.GetSowingRow(segment, 0);
            }

            int boundary = right ? sowingRow.Length - 1 :  0;
            int step     = right ?                   +1 : -1;

            for (; pathIndex != boundary; pathIndex += step)
            {
                if (sowingRow[pathIndex] != 'w')
                    break;
            }

            boundary = right ? sowingRow.Length : -1;

            int result = 0;
            for (int i = pathIndex + step; i != boundary; i += step)
            {
                if (sowingRow[i] == 'w')
                    break;
                ++result;
            }
            return result;
        }

        // Fast replacement for EndsWith("TL") || EndsWith("TR")
        public static bool EndsWithTurn(string ID)
        {
            var last2 = ID[ID.Length - 2];
            var last1 = ID[ID.Length - 1];
            return last2 == 'T' && (last1 == 'L' || last1 == 'R');
        }
    }
}
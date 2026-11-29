using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class ScrollRectNavigated : DirectionalMenuNavigated
    {
        [SerializeField] ScrollRectController scrollRect;



        public override void Up()
        {
            if (scrollRect.ScrollRectRows.Count == 0) return;

            // For simple scroll rects without row selecting, perform simple scrolling
            if (!scrollRect.ScrollRectRows[0].IsSelectable)
            {
                scrollRect.Scroll(scrollRect.IndexSnapped - 1);
                return;
            }

            scrollRect.GetRowsIndices(out int selectedRowIndex, out int centeredRowIndex);
            if (centeredRowIndex != -1)
            {
                if (selectedRowIndex == -1)             // If no selection, try to select the row that is in the center
                {
                    if (!TrySelectRow(centeredRowIndex))                    // In case something is blocking the selection of the next row, perform simple scrolling of the whole scroll rect
                        scrollRect.Scroll(scrollRect.IndexSnapped - 1);     //
                }
                else
                {
                    if (selectedRowIndex > centeredRowIndex)
                    {
                        if (!TrySelectRow(selectedRowIndex - 1))
                            scrollRect.Scroll(scrollRect.IndexSnapped - 1);
                    }
                    else if (selectedRowIndex < centeredRowIndex && scrollRect.IndexSnapped > 0)
                    {
                        scrollRect.Scroll(scrollRect.IndexSnapped - 1);
                    }
                    else
                    {
                        TrySelectRow(selectedRowIndex - 1);
                        scrollRect.Scroll(scrollRect.IndexSnapped - 1);
                    }
                }
            }
        }

        public override void Down()
        {
            if (scrollRect.ScrollRectRows.Count == 0) return;

            if (!scrollRect.ScrollRectRows[0].IsSelectable)
            {
                scrollRect.Scroll(scrollRect.IndexSnapped + 1);
                return;
            }

            scrollRect.GetRowsIndices(out int selectedRowIndex, out int centeredRowIndex);
            if (centeredRowIndex != -1)
            {
                if (selectedRowIndex == -1)
                {
                    if (!TrySelectRow(centeredRowIndex))
                        scrollRect.Scroll(scrollRect.IndexSnapped + 1);
                }
                else
                {
                    if (selectedRowIndex < centeredRowIndex)
                    {
                        if (!TrySelectRow(selectedRowIndex + 1))
                            scrollRect.Scroll(scrollRect.IndexSnapped + 1);
                    }
                    else if (selectedRowIndex > centeredRowIndex && scrollRect.IndexSnapped < scrollRect.LastIndex)
                    {
                        scrollRect.Scroll(scrollRect.IndexSnapped + 1);
                    }
                    else
                    {
                        TrySelectRow(selectedRowIndex + 1);
                        scrollRect.Scroll(scrollRect.IndexSnapped + 1);
                    }
                }
            }
        }

        bool TrySelectRow(int index)
        {
            bool result = true;

            if (scrollRect.ScrollRectRows.Count > 0)
            {
                index = Mathf.Clamp(index, 0, scrollRect.ScrollRectRows.Count - 1);
                scrollRect.ScrollRectRows[index].Select();

                scrollRect.GetRowsIndices(out int selectedRowIndex, out int centeredRowIndex);
                if (selectedRowIndex != index)
                    result = false;
            }

            return result;
        }
    }
}
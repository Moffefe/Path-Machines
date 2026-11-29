using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;



namespace CrazePath
{
    public class ScrollRectController : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        public List<object[]> RowsData
        {
            get;
            private set;
        }

        public int IndexSnapped
        {
            get;
            private set;
        }

        public int LastIndex => lastIndex;

        public List<ScrollRectRow> ScrollRectRows => bindings.Where(element => element.index != -1).OrderBy(element => element.index).Select(element => element.row).ToList();



        #region
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                isDragging = true;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                isDragging = false;
        }

        public void OnScroll(Vector2 position)
        {
            if (RowsData == null)
                return;

            Refresh();
            //backward?.SetInteractable(IndexSnapped > 0);                  // Disabled for correct navigation through UI with keyboard/gamepad
            //forward?.SetInteractable(IndexSnapped < lastIndex);           //
        }

        public void OnForwardClick()
        {
            if (RowsData == null)
                return;

            Scroll(IndexSnapped + 1);
        }

        public void OnBackwardClick()
        {
            if (RowsData == null)
                return;

            Scroll(IndexSnapped - 1);
        }
        #endregion;

        public void FillScrollRect(List<object[]> rowsData = null)
        {
            Revert();
            RowsData = rowsData ?? new List<object[]>();
            lastIndex = Math.Max(0, RowsData.Count - Mathf.FloorToInt(contentSize / rowSize));

            scrollRect.content.offsetMax = Vector2.zero;
            scrollRect.content.offsetMin = Vector2.zero;
            if (scrollRect.horizontal)
                scrollRect.content.offsetMax = new Vector2(Mathf.Max(0.0f, rowSize * RowsData.Count - scrollRect.content.rect.width), 0.0f);
            else
                scrollRect.content.offsetMin = new Vector2(0.0f, -Mathf.Max(0.0f, rowSize * RowsData.Count - scrollRect.content.rect.height));

            Scroll(0);
        }

        public void Scroll(int index)
        {
            index = Mathf.Clamp(index, 0, lastIndex);
            scrollRect.velocity = Vector2.zero;

            if (scrollRect.horizontal)
                scrollRect.content.anchoredPosition = new Vector2(index * -rowSize,              0f);
            else
                scrollRect.content.anchoredPosition = new Vector2(              0f, index * rowSize);

            OnScroll(default);
        }

        /// <summary>Finds the data index of a currently bound row.</summary>
        public int GetRowIndex(ScrollRectRow target)
        {
            return bindings.Find(element => element.row == target)?.index ?? -1;
        }

        /// <summary>Reveals and focuses a row through the existing virtualized bindings.</summary>
        public void FocusRow(int index)
        {
            if (RowsData == null || RowsData.Count == 0)
                return;

            index = Mathf.Clamp(index, 0, RowsData.Count - 1);
            int visibleRows = Mathf.Max(1, Mathf.FloorToInt(contentSize / rowSize));
            if (index < IndexSnapped)
                Scroll(index);
            else if (index >= IndexSnapped + visibleRows)
                Scroll(index - visibleRows + 1);
            bindings.Find(element => element.index == index)?.row.Select();
        }

        /// <summary>
        /// Retrieves the row indices of the selected and centered rows in the scrollRectRows list.
        /// </summary>
        /// <param name="selectedRowIndex">The index of the currently selected and highlighted row.</param>
        /// <param name="centeredRowIndex">The index of the row closest to the center of the displayed scroll rect.</param>
        public void GetRowsIndices(out int selectedRowIndex, out int centeredRowIndex)
        {
            selectedRowIndex = -1;
            centeredRowIndex = -1;
            var closestDistance = float.MaxValue;
            for (int i = 0; i < ScrollRectRows.Count; ++i)
            {
                var row = ScrollRectRows[i];

                if (row.IsSelected)
                    selectedRowIndex = i;

                var distance = Vector3.Distance(ToolBoxUI.GetWorldCenter(scrollRect.transform as RectTransform), ToolBoxUI.GetWorldCenter(row.transform as RectTransform));
                if (distance < closestDistance)
                {
                    centeredRowIndex = i;
                    closestDistance = distance;
                }
            }
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Tooltip("Shared Presentation contract.")][SerializeField] private PresentationSO presentationSO;
        [Serializable]
        private class Binding
        {
            public ScrollRectRow row;
            public int index;

            public Binding(ScrollRectRow row, int index)
            {
                this.row = row;
                this.index = index;
            }
        }



        [SerializeField] private RectTransform    row;
        [SerializeField] private float            snapVelocity;
        [SerializeField] private float            snapForce;
        [SerializeField] private ButtonController forward;
        [SerializeField] private ButtonController backward;

        [HideInInspector] [SerializeField] private ScrollRect    scrollRect;
        [HideInInspector] [SerializeField] private float         contentSize;
        [HideInInspector] [SerializeField] private float         rowSize;
        [HideInInspector] [SerializeField] private List<Binding> bindings;

        private int   currentButton = -1;
        private float buttonDuration;
        private float normalizedPosition;
        private float between;
        private int   lastIndex;
        private bool  isDragging;



        void Awake()
        {
            forward?.ButtonExposed.onPointerDown.AddListener(() =>
            {
                currentButton = 0;
                buttonDuration = 0f;
                OnForwardClick();
            });
            forward?.ButtonExposed.onPointerUp.AddListener(() =>
            {
                currentButton = -1;
            });
            backward?.ButtonExposed.onPointerDown.AddListener(() =>
            {
                currentButton = 1;
                buttonDuration = 0f;
                OnBackwardClick();
            });
            backward?.ButtonExposed.onPointerUp.AddListener(() =>
            {
                currentButton = -1;
            });
            scrollRect.onValueChanged.AddListener(OnScroll);
        }

        void LateUpdate()
        {
            ///Button Hold///
            if (currentButton != -1)
            {
                buttonDuration += Time.unscaledDeltaTime;

                if (buttonDuration >= 0.13f)
                {
                    buttonDuration = 0f;
                    switch (currentButton)
                    {
                        case 0:
                            if (IndexSnapped < lastIndex) presentationSO.PlaySound(SoundCue.ButtonDownScrollRect);
                            OnForwardClick();
                            break;

                        case 1:
                            if (IndexSnapped > 0) presentationSO.PlaySound(SoundCue.ButtonDownScrollRect);
                            OnBackwardClick();
                            break;
                    }
                }
            }

            ///Snapping///
            float mismatch;
            Vector2 direction;
            float rowSizeHalf = rowSize * 0.5f;
            if (between < rowSizeHalf)
            {
                mismatch = between / rowSizeHalf;
                direction = scrollRect.horizontal ? Vector2.right : Vector2.down;
            }
            else
            {
                mismatch = (rowSize - between) / rowSizeHalf;
                direction = scrollRect.horizontal ? Vector2.left : Vector2.up;
            }

            if (!isDragging                                  &&
                scrollRect.velocity.magnitude <= snapVelocity &&
                mismatch                      >= 0.05f)
            {
                Vector2 snapping = direction * (snapForce * mismatch * Time.unscaledDeltaTime);

                Vector2 antiEscape = Vector2.zero;
                float velocityDot = Vector2.Dot(direction, scrollRect.velocity);
                if (velocityDot < 0f)
                    antiEscape = -scrollRect.velocity * (snapForce * 0.02f * Time.unscaledDeltaTime);

                scrollRect.velocity += snapping + antiEscape;
            }
        }

        void OnDisable()
        {
            isDragging = false;
            Revert();
        }

        private void Revert()
        {
            RowsData     = null;
            IndexSnapped = 0;
            bindings.ForEach(element => element.index = -1);
            currentButton = -1;
        }

        private void Refresh()
        {
            int firstToShow = Mathf.Max(0, Mathf.FloorToInt((scrollRect.horizontal ? -scrollRect.content.anchoredPosition.x : scrollRect.content.anchoredPosition.y) / rowSize));

            normalizedPosition = CastVector(scrollRect.normalizedPosition);
            between            = Mathf.Abs(CastVector(scrollRect.content.anchoredPosition) % rowSize);
            if (scrollRect.horizontal)
            {
                if (normalizedPosition <= 0f)
                    IndexSnapped = 0;
                else if (normalizedPosition >= 1f)
                    IndexSnapped = lastIndex;
                else
                    IndexSnapped = (between < rowSize * 0.5f) ? firstToShow : firstToShow + 1;
            }
            else
            {
                if (normalizedPosition >= 1f)
                    IndexSnapped = 0;
                else if (normalizedPosition <= 0f)
                    IndexSnapped = lastIndex;
                else
                    IndexSnapped = (between < rowSize * 0.5f) ? firstToShow : firstToShow + 1;
            }

            List<int> indexesToShow = new List<int>();
            for (int i = firstToShow; i < firstToShow + bindings.Count; ++i)
            {
                if (i >= RowsData.Count)
                    break;
                indexesToShow.Add(i);
            }

            var spareBindings = new List<Binding>();
            foreach (var binding in bindings)
            {
                if (indexesToShow.Contains(binding.index))
                {
                    indexesToShow.Remove(binding.index);
                    continue;
                }

                spareBindings.Add(binding);
            }

            foreach (int index in indexesToShow)
            {
                var binding = spareBindings[0];
                spareBindings.Remove(binding);

                binding.index = index;
                binding.row.RectTransform.gameObject.SetActive(true);
                binding.row.RectTransform.anchoredPosition = scrollRect.horizontal ? new Vector2(index * rowSize, 0.0f) : new Vector2(0.0f, -index * rowSize);
                binding.row.Show(RowsData[index]);
            }

            foreach (var binding in spareBindings)
            {
                binding.index = -1;
                binding.row.RectTransform.gameObject.SetActive(false);
            }
        }

        private float CastVector(Vector2 vector)
        {
            if (scrollRect.horizontal)
                return vector.x;
            else
                return vector.y;
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                RectTransform rectTransform = GetComponent<RectTransform>();
                rectTransform.localRotation = Quaternion.identity;
                rectTransform.localScale    = Vector3.one;

                if (snapVelocity < 0f ||
                    snapForce    < 0f)
                {
                    throw new Exception();
                }

                if (forward != null || backward != null)
                {
                    if(forward == null || backward == null || forward == backward)
                        throw new Exception();
                }

                RectMask2D mask = GetComponent<RectMask2D>();
                scrollRect      = GetComponent<ScrollRect>();
                if (mask       == null ||
                    scrollRect == null)
                {
                    throw new Exception();
                }
                if (scrollRect.horizontal == scrollRect.vertical)
                    throw new Exception();
                scrollRect.viewport = rectTransform;
                scrollRect.content.anchorMin = Vector2.zero;
                scrollRect.content.anchorMax = Vector2.one;
                scrollRect.content.offsetMin = Vector2.zero;
                scrollRect.content.offsetMax = Vector2.zero;
                scrollRect.content.pivot = scrollRect.horizontal ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 1f);
                scrollRect.scrollSensitivity = 50f;

                if (row.pivot != scrollRect.content.pivot)
                    throw new Exception();
                if (scrollRect.horizontal)
                {
                    if (row.anchorMin != Vector2.zero || row.anchorMax != new Vector2(0f, 1f))
                        throw new Exception();
                }
                else
                {
                    if (row.anchorMin != new Vector2(0f, 1f) || row.anchorMax != Vector2.one)
                        throw new Exception();
                }
                if(row.GetComponent<AspectRatioFitter>() != null || row.GetComponent<ScrollRectRow>() == null)
                    throw new Exception();

                contentSize = scrollRect.horizontal ? scrollRect.content.rect.width : scrollRect.content.rect.height;
                rowSize     = scrollRect.horizontal ?                row.rect.width :                row.rect.height;

                List<GameObject> toDestroy = new List<GameObject>();
                foreach (Transform child in scrollRect.content)
                {
                    if (PrefabUtility.GetPrefabInstanceStatus(child.gameObject) != PrefabInstanceStatus.Connected)
                        toDestroy.Add(child.gameObject);
                }
                toDestroy.ForEach(element => DestroyImmediate(element));
                toDestroy.Clear();

                int rowCount = Mathf.CeilToInt(contentSize / rowSize) + 1;
                if (rowCount - scrollRect.content.childCount > 0)
                {
                    for (int i = scrollRect.content.childCount; i < rowCount; ++i)
                    {
                        RectTransform rowInstance = (PrefabUtility.InstantiatePrefab(row.gameObject, scrollRect.content) as GameObject).GetComponent<RectTransform>();
                        rowInstance.anchoredPosition = scrollRect.horizontal ? new Vector2(i * rowSize, 0.0f) : new Vector2(0.0f, i * -rowSize);
                    }
                }
                else
                {
                    for (int i = scrollRect.content.childCount - 1; i >= rowCount; --i)
                        toDestroy.Add(scrollRect.content.GetChild(i).gameObject);
                    toDestroy.ForEach(element => DestroyImmediate(element));
                }

                bindings = new List<Binding>();
                foreach (var row in scrollRect.content.GetComponentsInChildren<ScrollRectRow>())
                    bindings.Add(new Binding(row, -1));
            }
            catch (Exception e)
            {
                var st    = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line  = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect ScrollRectController: {ToolBox.GetChildPath(root, toValidate, true)} Exception line: {line}");
            }
        }
#endif
    }
}

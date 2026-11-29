using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class PathPrefab : PrefabBehaviour
    {
#if UNITY_EDITOR
        [SerializeField] private bool updatePositions;



        void OnValidate()
        {
            if (updatePositions)
            {
                updatePositions = false;
                Debug.Log("Update Positions");
                EditorCoroutines.Execute(UpdatePositions());
            }
        }

        public IEnumerator UpdatePositions()
        {
            List<Vector3> positions = new List<Vector3>();
            foreach (Transform child in transform.Find("Points"))
            {
                child.name = $"Point_{child.GetSiblingIndex()}";
                positions.Add(child.position);
            }
            GetComponent<LineRenderer>().positionCount = positions.Count;
            GetComponent<LineRenderer>().SetPositions(positions.ToArray());

            Transform colliders = AddObjectIfMissing("Colliders");
            DestroyChildren(colliders);
            for (int i = 0; i < positions.Count - 1; ++i)
            {
                BoxCollider boxCollider = new GameObject($"BoxCollider_{i}", typeof(BoxCollider)).GetComponent<BoxCollider>();
                boxCollider.gameObject.layer = LayerMask.NameToLayer("Path");
                boxCollider.transform.SetParent(colliders);
                boxCollider.isTrigger = true;

                Vector3 direction = positions[i + 1] - positions[i];
                boxCollider.transform.position = positions[i] + (direction * 0.5f);
                boxCollider.transform.forward = direction;
                boxCollider.size = new Vector3(0.5f, 0.5f, direction.magnitude + 0.5f);

                boxCollider.gameObject.AddComponent<PathCollider>().index = i;
            }

            ToolBox.DirtyPrefab();
            yield break;
        }
#endif
    }
}
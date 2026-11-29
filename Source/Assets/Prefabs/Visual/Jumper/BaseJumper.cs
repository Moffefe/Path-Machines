using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public class BaseJumper : MonoBehaviour
    {
        public Path    fromPath;
        public Vector3 fromPosition;
        public Path    toPath;



        public void SetJumper(Path fromPath, Vector3 fromPosition, int fromIndex, Path toPath)
        {
            this.fromPath     = fromPath;
            this.fromPosition = fromPosition;
            this.toPath       = toPath;

            transform.position = fromPosition;
            transform.rotation = Quaternion.LookRotation(fromPath.Points[fromIndex] - fromPath.Points[fromIndex - 1]);
            transform.Rotate(0.0f, fromPath.GetNeighbourPaths().Contains(toPath) ? 60.0f : -60.0f, 0.0f);

            StartAnimation();
            StartCoroutine(TimerCoroutine());
        }

        public void UnsetJumper()
        {
            Destroy(gameObject);
        }

        public virtual void StartAnimation()
        {}

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        private IEnumerator TimerCoroutine()
        {
            yield return new WaitForSeconds(15.0f);
            UnsetJumper();
        }
    }
}
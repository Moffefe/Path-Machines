using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class EnemyFaceController : MonoBehaviour
    {
        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [Serializable]
        private class Face
        {
            public GameObject face;
            public int        animationIndex;

            public Face(GameObject face, int animationIndex)
            {
                this.face           = face;
                this.animationIndex = animationIndex;
            }
        }

        [Serializable]
        private class FaceAnimation
        {
            public int       animation;
            public List<int> breaks;

            public FaceAnimation(int animation, List<int> breaks)
            {
                this.animation = animation;
                this.breaks    = breaks;
            }
        }



        [SerializeField] private List<Face> faces;

        [SerializeField] [HideInInspector] private Animator            animator;
        [SerializeField] [HideInInspector] private List<FaceAnimation> faceAnimations;

        private int current;



        void OnEnable()
        {
            current = UnityEngine.Random.Range(0, faces.Count);
            for (int i = 0; i < faces.Count; ++i)
                faces[i].face.SetActive(current == i);

            current = faces[current].animationIndex;
            animator.SetTrigger(faceAnimations[current].animation);
            if (faceAnimations[current].breaks.Count > 0)
                StartCoroutine("IdleCoroutine");
        }

        private IEnumerator IdleCoroutine()
        {
            var breaks = faceAnimations[current].breaks;

            yield return new WaitForSeconds(UnityEngine.Random.Range(0f, 10f));
            animator.SetTrigger(breaks[UnityEngine.Random.Range(0, breaks.Count)]);

            while (true)
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(7f, 15f));
                animator.SetTrigger(breaks[UnityEngine.Random.Range(0, breaks.Count)]);
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            try
            {
                {
                    this.animator = transform.Find("Hook").GetComponent<Animator>();
                    this.animator.avatar          = null;
                    this.animator.applyRootMotion = false;
                    this.animator.updateMode      = AnimatorUpdateMode.Normal;
                    this.animator.cullingMode     = AnimatorCullingMode.CullCompletely;

                    var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(GetComponentInChildren<Animator>().runtimeAnimatorController));
                    if (animator.layers.Length != 1)
                        throw new Exception();

                    List<string> stateNames = animator.layers[0].stateMachine.states.Select(element => element.state.name).ToList();
                    faceAnimations = new List<FaceAnimation>();
                    stateNames.Where(element => element.StartsWith("Idle") && element.Split('_').Length == 2)
                              .OrderBy(element => int.Parse(element.Split('_')[1]))
                              .ToList()
                              .ForEach(element =>
                              {
                                  var breaks = stateNames.Where(element_1 => element_1.StartsWith(element + '_'))
                                                         .Select(element_1 => Animator.StringToHash(element_1)).ToList();
                                  faceAnimations.Add(new FaceAnimation(Animator.StringToHash(element), breaks));
                              });

                    foreach (var state in animator.layers[0].stateMachine.states)
                    {
                        if (animator.parameters.FirstOrDefault(element => element.name == state.state.name) == null)
                            throw new Exception();

                        if (state.state.motion == null || state.state.motion.name != state.state.name)
                            throw new Exception();

                        state.state.speed                      = 1f;
                        state.state.speedParameterActive       = false;
                        state.state.timeParameterActive        = false;
                        state.state.mirror                     = false;
                        state.state.mirrorParameterActive      = false;
                        state.state.cycleOffset                = 0f;
                        state.state.cycleOffsetParameterActive = false;
                        state.state.iKOnFeet                   = false;
                        state.state.writeDefaultValues         = true;
                    }

                    foreach (var state in animator.layers[0].stateMachine.states)
                    {
                        void CheckTransition(string destination)
                        {
                            if (state.state.transitions.Length != 1)
                                throw new Exception();

                            foreach (var transition in state.state.transitions)
                            {
                                if (transition.destinationState.name != destination)
                                    throw new Exception();

                                transition.solo               = false;
                                transition.mute               = false;
                                transition.hasExitTime        = true;
                                transition.exitTime           = 1f;
                                transition.hasFixedDuration   = true;
                                transition.duration           = 0.2f;
                                transition.offset             = 0f;
                                transition.interruptionSource = UnityEditor.Animations.TransitionInterruptionSource.None;

                                var conditions = transition.conditions;
                                foreach (var condition in conditions)
                                    transition.RemoveCondition(condition);
                            }
                        }

                        if (state.state.name.StartsWith("Idle") && state.state.name.Split('_').Length == 3)
                        {
                            string destination = state.state.name.Substring(0, state.state.name.LastIndexOf('_'));
                            CheckTransition(destination);
                        }
                    }

                    foreach (var transition in animator.layers[0].stateMachine.anyStateTransitions)
                    {
                        transition.solo                = false;
                        transition.mute                = false;
                        transition.hasExitTime         = false;
                        transition.exitTime            = 1f;
                        transition.hasFixedDuration    = true;
                        transition.duration            = 0.2f;
                        transition.offset              = 0f;
                        transition.interruptionSource  = UnityEditor.Animations.TransitionInterruptionSource.None;
                        transition.canTransitionToSelf = true;

                        if (transition.conditions.Length != 1 || transition.conditions[0].parameter != transition.destinationState.name)
                            throw new Exception();
                    }

                    ToolBox.ResetAnimatorParameters(animator);
                }

                var hookFaces = new List<GameObject>();
                foreach (Transform child in transform.Find("Hook"))
                    hookFaces.Add(child.gameObject);
                if (hookFaces.Count == 0)
                    throw new Exception();

                if (faces == null)
                    faces = new List<Face>();
                while (faces.Count != hookFaces.Count)
                {
                    if (faces.Count < hookFaces.Count)
                        faces.Add(new Face(null, -1));
                    else if (faces.Count > hookFaces.Count)
                        faces.RemoveAt(faces.Count - 1);
                }
                for (int i = 0; i < faces.Count; ++i)
                    faces[i].face = hookFaces[i];
                foreach (var face in faces)
                {
                    if (face.animationIndex < 0 || face.animationIndex >= faceAnimations.Count)
                        throw new Exception();
                }
            }
            catch (Exception e)
            {
                var st    = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line  = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect EnemyFaceController! Prefab: {ToolBox.GetChildPath(root, toValidate, true)}\nException line: {line}");
            }
        }
#endif
    }
}
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class AvatarController : MonoBehaviour
    {
        public void Begin(List<DataStore.AvatarUpgrade> avatarUpgrades)
        {
            ClearHooks();

            foreach (var avatarUpgrade in avatarUpgrades)
            {
                switch (avatarUpgrade.ID)
                {
                    case "BodyColor":
                        foreach (var renderer in body)
                            renderer.material.color = ColorLibrary.Instance.GetColor(avatarUpgrade.color);
                        break;

                    case "EyeColor":
                        foreach (var renderer in eyes)
                            renderer.material.color = ColorLibrary.Instance.GetColor(avatarUpgrade.color);
                        break;

                    default:
                        Upgrade upgrade = UpgradeLibrary.Instance.GetUpgrade(avatarUpgrade.ID);
                        if (upgrade.hook != "Health")
                        {
                            Transform hook = hooks.Find(element => element.name == upgrade.hook);
                            if (hook != null)
                            {
                                spawnedUpgrades.Add(PoolController.Instances["MenuPool"].Spawn(avatarUpgrade.ID, Vector3.zero, Quaternion.identity, hook, false));
                                // TODO: Zmiana koloru upgrade
                            }
                        }
                        break;
                }
            }

            blinkHooks = hooks.Select(element => element.GetComponentsInChildren<Renderer>())
                              .SelectMany(element => element).ToArray();
        }

        public void Idle()
        {
            animator.SetTrigger(idle);
        }

        public void Run()
        {
            animator.SetTrigger(run);
        }

        public void DeathDefault()
        {
            animator.SetTrigger(deathDefault);
        }

        public void Show(bool toggle, bool includeParticles = true)
        {
            foreach (var element in blink)
            {
                if (element is ParticleSystemRenderer && !includeParticles)
                    continue;
                element.enabled = toggle;
            }

            foreach (var element in blinkHooks)
            {
                element.enabled = toggle;
            }
        }

        public void Collide(bool toggle)
        {
            collider.enabled = toggle;
        }

        public void Blink(float frequency, float duration = 0f)
        {
            if (blinkCoroutine != null)
                StopCoroutine(blinkCoroutine);
            blinkCoroutine = StartCoroutine(BlinkCoroutine(frequency, duration));
        }

        public void DustTrails(bool toggle, float duration = 0f)
        {
            if (dustTrailsCoroutine != null)
                StopCoroutine(dustTrailsCoroutine);
            dustTrailsCoroutine = StartCoroutine(DustTrailsCoroutine(toggle, duration));
        }

        public bool IsUpgradeCompatible(Upgrade upgrade)
        {
            if (upgrade.name == "BodyColor" && body.Count > 0)
                return true;

            if (upgrade.name == "EyeColor" && eyes.Count > 0)
                return true;

            if (hooks.Exists(element => element.name == upgrade.hook))
                return true;

            return false;
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private List<Renderer>       body;
        [SerializeField] private List<Renderer>       eyes;
        [SerializeField] private List<ParticleSystem> dustTrails;
        [SerializeField] private List<Transform>      hooks;

        private Renderer[] blink;
        private Renderer[] blinkHooks;
        private Collider   collider;
        private Animator   animator;
        private int        idle;
        private int        run;
        private int        deathDefault;

        private readonly List<SpawnLink> spawnedUpgrades = new();
        private Coroutine blinkCoroutine;
        private Coroutine dustTrailsCoroutine;



        void Awake()
        {
            blink        = GetComponentsInChildren<Renderer>();
            blinkHooks   = new Renderer[0];
            collider     = GetComponentInChildren<Collider>();
            animator     = GetComponentInChildren<Animator>();
            idle         = Animator.StringToHash("Idle");
            run          = Animator.StringToHash("Run");
            deathDefault = Animator.StringToHash("DeathDefault");
        }

        void OnDisable()
        {
            if (blinkCoroutine != null)
                StopCoroutine(blinkCoroutine);
            Show(true);

            ClearHooks();
        }

        private void ClearHooks()
        {
            foreach (SpawnLink upgrade in spawnedUpgrades)
                upgrade.Despawn();
            spawnedUpgrades.Clear();

            blinkHooks = new Renderer[0];
        }

        private IEnumerator BlinkCoroutine(float frequency, float duration)
        {
            int to = Mathf.FloorToInt(frequency * duration);
            for (int i = 0; i < to; ++i)
            {
                Show(true, false);
                yield return new WaitForSeconds(0.5f / frequency);

                Show(false, false);
                yield return new WaitForSeconds(0.5f / frequency);
            }
            Show(true);
        }

        private IEnumerator DustTrailsCoroutine(bool toggle, float duration)
        {
            foreach (var element in dustTrails)
            {
                if (toggle)
                    element.Play();
                else
                    element.Stop();
            }
            yield return new WaitForSeconds(duration);

            foreach (var element in dustTrails)
            {
                if (!toggle)
                    element.Play();
                else
                    element.Stop();
            }
        }

#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            Material bodyMaterial = null;
            Material eyesMaterial = null;
            if (body.Count > 0)
            {
                bodyMaterial = body[0].sharedMaterial;
                foreach (var element in body)
                {
                    if (element.sharedMaterial != bodyMaterial)
                        Debug.LogError($"Incorrect AvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");
                }
            }
            if (eyes.Count > 0)
            {
                eyesMaterial = eyes[0].sharedMaterial;
                foreach (var element in eyes)
                {
                    if (element.sharedMaterial != eyesMaterial)
                        Debug.LogError($"Incorrect AvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");
                }
            }
            if (bodyMaterial != null && eyesMaterial != null && bodyMaterial == eyesMaterial)
                Debug.LogError($"Incorrect AvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");

            if (dustTrails.Distinct().Count() != dustTrails.Count ||
                dustTrails.Any(element => element == null)        ||
                hooks.Distinct().Count() != hooks.Count           ||
                hooks.Any(element => element == null))
            {
                Debug.LogError($"Incorrect AvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");
            }

            {
                List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/NonVisual/Libraries/Upgrade/Files" })
                                     .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                     .ToList();

                var upgrades = new List<Upgrade>();
                foreach (string path in paths)
                    upgrades.Add(AssetDatabase.LoadAssetAtPath<Upgrade>(path));
                upgrades.RemoveAll(element => element == null);                     //  Folder paths are included with assets, we must remove them

                if (hooks.Exists(hook => !upgrades.Exists(upgrade => upgrade.hook == hook.name)))
                    Debug.LogError($"Incorrect AvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");
            }

            Collider[] colliders = GetComponentsInChildren<Collider>();
            if (colliders.Length != 1)
            {
                Debug.LogError($"Incorrect AvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");
            }
            else
            {
                if (!(colliders[0] is BoxCollider))
                    Debug.LogError($"Incorrect collider in AvatarController, use BoxCollider for better avatar scaling: {ToolBox.GetChildPath(root, toValidate, true)}");
            }

            {
                var animator = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(AssetDatabase.GetAssetPath(GetComponentInChildren<Animator>().runtimeAnimatorController));
                if (animator.layers.Length != 1)
                    Debug.LogError($"Incorrect layer count in AvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");

                List<string> stateNames = animator.layers[0].stateMachine.states.Select(element => element.state.name).ToList();
                if (!stateNames.Contains("Idle") ||
                    !stateNames.Contains("Run")  ||
                    !stateNames.Contains("DeathDefault"))
                {
                    Debug.LogError($"Missing state in AvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");
                }
                if (stateNames.Count > 3)
                    Debug.LogError($"Forbidden state in AvatarController: {ToolBox.GetChildPath(root, toValidate, true)}");

                foreach (var state in animator.layers[0].stateMachine.states)
                {
                    if (animator.parameters.FirstOrDefault(element => element.name == state.state.name) == null)
                        Debug.LogError($"Missing parameter for state {state.state.name} in AvatarAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");

                    if (state.state.motion == null || state.state.motion.name != state.state.name)
                        Debug.LogError($"Incorrect motion in state {state.state.name} in AvatarAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");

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
                        Debug.LogError($"Incorrect transition Any -> {transition.destinationState.name} in AvatarAnimator: {ToolBox.GetChildPath(root, toValidate, true)}");
                }

                ToolBox.ResetAnimatorParameters(animator);
            }
        }
#endif
    }
}

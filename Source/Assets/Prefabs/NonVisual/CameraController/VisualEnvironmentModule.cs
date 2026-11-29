using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Read-only environment bindings and a shared per-frame local-light budget.</summary>
    public sealed class VisualEnvironmentContext
    {
        public Camera Camera { get; }
        public Transform Target { get; }
        public Transform ReflectionExclusion { get; }
        public VisualEnvironmentProfile Profile { get; }
        public bool IsActive { get; internal set; }
        public bool IsReleased { get; internal set; }

        private readonly int maximumLights;
        private readonly int maximumShadowLights;
        private readonly Dictionary<int, bool> lights = new Dictionary<int, bool>();
        private int budgetFrame = -1;
        private int shadowLights;



        internal VisualEnvironmentContext(Camera camera, Transform target, Transform reflectionExclusion, VisualEnvironmentProfile profile, int maximumLights, int maximumShadowLights)
        {
            Camera = camera;
            Target = target;
            ReflectionExclusion = reflectionExclusion;
            Profile = profile;
            this.maximumLights = maximumLights;
            this.maximumShadowLights = maximumShadowLights;
        }

        public bool TryUseLight(Light light, bool wantsShadows, out bool canCastShadows)
        {
            if (budgetFrame != Time.frameCount)
            {
                lights.Clear();
                shadowLights = 0;
                budgetFrame = Time.frameCount;
            }
            int id = light.GetInstanceID();
            if (lights.TryGetValue(id, out canCastShadows))
                return !IsReleased;
            canCastShadows = wantsShadows && shadowLights < maximumShadowLights;
            if (IsReleased || lights.Count >= maximumLights)
                return false;
            lights.Add(id, canCastShadows);
            if (canCastShadows)
                ++shadowLights;
            return true;
        }
    }

    /// <summary>Registers local presentation with the current environment, including late pooled spawns.</summary>
    public abstract class VisualEnvironmentModule : MonoBehaviour
    {
        internal static readonly List<VisualEnvironmentModule> Modules = new List<VisualEnvironmentModule>();

        protected VisualEnvironmentContext Context { get; private set; }
        protected bool IsEnvironmentActive => Context != null && Context.IsActive && !Context.IsReleased;



        protected virtual void OnEnable()
        {
            if (!Application.isPlaying)
                return;
            Modules.Add(this);
            Prepare(VisualEnvironmentController.Current);
        }

        protected virtual void OnDisable()
        {
            Modules.Remove(this);
            Release();
        }

        internal void Prepare(VisualEnvironmentContext context)
        {
            Release();
            Context = context;
            if (context != null)
                OnEnvironmentPrepared();
        }

        internal void Release()
        {
            if (Context != null)
                OnEnvironmentReleased();
            Context = null;
        }

        protected virtual void OnEnvironmentPrepared() { }
        protected virtual void OnEnvironmentReleased() { }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetModules()
        {
            Modules.Clear();
        }
    }
}

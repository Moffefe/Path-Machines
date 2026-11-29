using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;



namespace CrazePath
{
    public class NetworkTime : MonoBehaviour
    {






        public void Sync()
        {
            ToolBox.StartCoroutineHolder(gameObject, ref syncCoroutine, SyncCoroutine());
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] string uri;
        [SerializeField] float  refreshInterval;
        [SerializeField] float  refreshIntervalError;

        float    timeFromSyncTry;
        float    pauseBeginTime;

        CoroutineHolder syncCoroutine;



        [Tooltip("Shared NetworkTime contract.")][SerializeField] private NetworkTimeSO networkTimeSO;
        private void Awake()
        {
            networkTimeSO.IsSynced = false;
            networkTimeSO.IsPaused = false;
            networkTimeSO.syncedTime = default;
            networkTimeSO.timeFromSyncSuccess = 0f;
            Sync();

        }

        void Update()
        {
            if (networkTimeSO.IsPaused) return;

            networkTimeSO.timeFromSyncSuccess += Time.unscaledDeltaTime;
            timeFromSyncTry     += Time.unscaledDeltaTime;

            bool needSync = false;
            if (!syncCoroutine.Running)
            {
                if (networkTimeSO.IsSynced)
                {
                    if (networkTimeSO.timeFromSyncSuccess >= refreshInterval)
                        needSync = true;
                }
                else
                {
                    if (timeFromSyncTry >= refreshIntervalError)
                        needSync = true;
                }
            }

            if (needSync)
            {
                networkTimeSO.IsSynced = false;
                networkTimeSO.desynced.Raise();
                Sync();
            }
        }

        void OnApplicationPause(bool pause)
        {
            if (pause)
                Pause();
            else
                UnPause();
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus)
                UnPause();
            else
                Pause();
        }

        void Pause()
        {
            if (networkTimeSO.IsPaused) return;

            networkTimeSO.IsPaused = true;
            pauseBeginTime = Time.realtimeSinceStartup;
        }

        void UnPause()
        {
            if (!networkTimeSO.IsPaused) return;

            networkTimeSO.IsPaused = false;
            var backgroundTime = Time.realtimeSinceStartup - pauseBeginTime;
            networkTimeSO.timeFromSyncSuccess += backgroundTime;
            timeFromSyncTry     += backgroundTime;
        }

        IEnumerator SyncCoroutine()
        {
            var request = UnityWebRequest.Get(uri);
            request.timeout = 3;
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                if (long.TryParse(request.downloadHandler.text, out long ticks))
                {
                    networkTimeSO.IsSynced = true;
                    networkTimeSO.syncedTime = new DateTime(ticks);
                    networkTimeSO.timeFromSyncSuccess = 0f;
                    networkTimeSO.synced.Raise();
                }
            }

            timeFromSyncTry = 0f;
        }
    }
}

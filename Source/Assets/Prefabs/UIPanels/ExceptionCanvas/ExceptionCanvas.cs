using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    public class ExceptionCanvas : SingletonPersistent<ExceptionCanvas>
    {
        public void Show(string message, string stackTrace)
        {
            #if DEBUGGING_MODE
            if (!ExceptionPanel.gameObject.activeInHierarchy)
            {
                ExceptionPanel.Find("Version").GetComponent<Text>().text = $"version {Application.version}";
                ExceptionPanel.Find("Message").GetComponent<Text>().text = message;
                ExceptionPanel.Find("Stack").GetComponent<Text>().text   = stackTrace;
                ExceptionPanel.gameObject.SetActive(true);
            }
            #else
            // TODO: Wyswietl ladne okno z przeprosinami i zaproponuj wyslanie raportu z bledem, po tym zatrzymaj gre
            #endif
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private RectTransform ExceptionPanel;



        protected override void Awake()
        {
            base.Awake();

            Application.logMessageReceived += (string logString, string stackTrace, LogType type) =>
            {
                if (type != LogType.Log                                   &&
                    !logString.Contains("doesn't have _Stencil property") &&
                    !logString.Contains("wasn't spawned from this pool"))
                {
                    Show(logString, stackTrace);
                }
            };
        }
    }
}
using System;
using UnityEngine;

namespace SuperDodgeball
{
    public sealed partial class DodgeApp
    {
        void ApplyAutomationArguments()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            string[] args = Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,"--check-industrial-venues")>=0)
            {
                StartCoroutine(CheckIndustrialVenues(args));
                return;
            }
            if(Array.IndexOf(args,"--check-tutorial")>=0)
            {
                StartCoroutine(CheckLesson(args));
                return;
            }
            string role = Array.Find(args, a => a.StartsWith("--dodge-smoke="));
            if (role != null) gameObject.AddComponent<DodgeMvpSmoke>().Initialize(role.Substring("--dodge-smoke=".Length), args);
#endif
        }
    }
}

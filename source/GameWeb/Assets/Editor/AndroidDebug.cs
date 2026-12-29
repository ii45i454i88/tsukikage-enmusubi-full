using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Tsukikage.EditorTools
{
    public static class AndroidDebug
    {
        public static void Dump()
        {
            Debug.Log("[Dbg] pref AndroidNDKRoot=" + EditorPrefs.GetString("AndroidNDKRoot", "<none>"));
            Debug.Log("[Dbg] pref AndroidNdkPath=" + EditorPrefs.GetString("AndroidNdkPath", "<none>"));
            Debug.Log("[Dbg] pref AndroidNdkEmbeddedPath=" + EditorPrefs.GetString("AndroidNdkEmbeddedPath", "<none>"));

            var t = Type.GetType("UnityEditor.Android.AndroidExternalToolsSettings, UnityEditor.Android.Extensions");
            var p = t.GetProperty("ndkRootPath", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Debug.Log("[Dbg] ndkRootPath(before)=" + p.GetValue(null));

            string ndk = @"D:\0\1\新建文件夹\Editor\Data\PlaybackEngines\AndroidPlayer\NDK";
            try
            {
                p.SetValue(null, ndk);
                Debug.Log("[Dbg] set ok");
            }
            catch (Exception e)
            {
                Debug.Log("[Dbg] set outer=" + e.Message);
                if (e.InnerException != null) Debug.Log("[Dbg] set inner=" + e.InnerException.GetType() + ":" + e.InnerException.Message);
            }
            Debug.Log("[Dbg] ndkRootPath(after)=" + p.GetValue(null));

            var t2 = Type.GetType("UnityEditor.Android.AndroidNDKTools, UnityEditor.Android.Extensions");
            if (t2 != null)
            {
                var gm = t2.GetMethod("GetInstance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                object inst = null;
                try { inst = gm.Invoke(null, null); Debug.Log("[Dbg] GetInstance=" + (inst == null ? "null" : inst.GetType().Name)); }
                catch (Exception e) { Debug.Log("[Dbg] GetInstance EX=" + e.Message + (e.InnerException != null ? " / " + e.InnerException.Message : "")); }
                if (inst != null)
                {
                    foreach (var f in inst.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                    {
                        string v; try { v = "" + f.GetValue(inst); } catch { v = "?"; }
                        Debug.Log("[Dbg] ndk field " + f.Name + " = " + v);
                    }
                }
            }
            EditorApplication.Exit(0);
        }
    }
}

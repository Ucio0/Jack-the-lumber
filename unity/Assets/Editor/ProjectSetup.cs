#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// The port renders in linear colour like the web game (three.js with sRGB output),
// and uses the old Input Manager. Set both once when the project opens.
[InitializeOnLoad]
static class ProjectSetup
{
    static ProjectSetup()
    {
        if (PlayerSettings.colorSpace != ColorSpace.Linear) { PlayerSettings.colorSpace = ColorSpace.Linear; Debug.Log("Timber trail: colour space set to Linear"); }
    }
}
#endif

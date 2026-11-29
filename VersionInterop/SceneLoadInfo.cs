#if HK1221_OR_OLDER
// ReSharper disable once CheckNamespace
internal class SceneLoadInfo
{
    public string SceneName;
    public string EntryGateName;
    // ChangeToScene never fades the camera out
    public bool PreventCameraFadeOut;
}
#endif

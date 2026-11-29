global using CustomSceneManager = global::SceneManager;
#if HK1221_OR_OLDER
global using HollowKnightInputModule = InControl.InControlInputModule;
global using Profiler = DebugMod.Helpers.Profiler;
#else
global using ModHooks = Modding.ModHooks;
global using SceneLoadInfo = GameManager.SceneLoadInfo;
#endif
#if HK1578_OR_OLDER
global using LanguageCode = Language.LanguageCode;
#endif

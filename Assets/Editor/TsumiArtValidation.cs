using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class TsumiArtValidation
{
    static int step;
    static double began, wait;
    static FishingSession session;
    static FishingScenery scenery;
    static FishingInterface ui;
    static Vector2 cloudStart;
    static float waterStart;
    static bool error;
    const string Result = "C:/Temp/opencode/tsumi-validation.txt";

    static TsumiArtValidation()
    {
        if (!SessionState.GetBool("TsumiValidation", false)) return;
        step = SessionState.GetInt("TsumiValidationStep", 0);
        cloudStart = new Vector2(SessionState.GetFloat("TsumiCloudStart", 0), 0);
        waterStart = SessionState.GetFloat("TsumiWaterStart", 0);
        Attach();
    }
    public static void Run()
    {
        SessionState.SetInt("TsumiOldPlayOptions", (int)EditorSettings.enterPlayModeOptions);
        SessionState.SetBool("TsumiOldPlayEnabled", EditorSettings.enterPlayModeOptionsEnabled);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        step = 0; error = false;
        SessionState.SetInt("TsumiValidationStep", 0);
        File.WriteAllText(Result, "Tsumi art runtime validation\n");
        SessionState.SetBool("TsumiValidation", true);
        EditorSceneManager.OpenScene("Assets/Scenes/FishingPrototype.unity");
        Attach(); EditorApplication.isPlaying = true;
    }
    static void Attach()
    {
        began = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
    }
    static void Log(string text, string trace, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception) return;
        error = true; File.AppendAllText(Result, text + "\n" + trace + "\n");
    }
    static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
        File.AppendAllText(Result, "PASS: " + label + "\n");
    }
    static void Open(string page) => typeof(FishingInterface).GetMethod("Open", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, new object[] { page });
    static void Tick()
    {
        if (EditorApplication.timeSinceStartup - began > 120) { End("Timeout", 1); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            session = UnityEngine.Object.FindFirstObjectByType<FishingSession>();
            scenery = UnityEngine.Object.FindFirstObjectByType<FishingScenery>();
            ui = UnityEngine.Object.FindFirstObjectByType<FishingInterface>();
            if (!session || !scenery || !ui) return;
            if (step == 0)
            {
                session = UnityEngine.Object.FindFirstObjectByType<FishingSession>();
                scenery = UnityEngine.Object.FindFirstObjectByType<FishingScenery>();
                ui = UnityEngine.Object.FindFirstObjectByType<FishingInterface>();
                if (!session || !scenery || !ui) return;
                FishingStorage.TestDirectory = "C:/Temp/opencode/tsumi-test-" + Guid.NewGuid().ToString("N");
                session.StartGame(true); Open("");
                Check(session.catalog.fish.Length == 8 && session.catalog.Find("karp") == null && session.catalog.Find("sterlyad").difficulty > .9f, "sterlet replaces carp and has high difficulty");
                Check(session.catalog.fish.TrueForAll(f => f.icon), "all eight fish have authored sprites");
                Check(FishingUi.Font == session.catalog.interfaceFont && FishingUi.Font.HasCharacter('Я') && FishingUi.Font.HasCharacter('ё'), "selected font supports Cyrillic");
                Check(scenery.night.material.shader.name == "FishingCat/EnvironmentMultiply", "real multiplication shader assigned");
                Check(scenery.night.transform.GetSiblingIndex() < scenery.night.transform.parent.Find("HUD").GetSiblingIndex(), "UI is above multiplication layer");
                var legacy = new FishingSave(); legacy.inventory.Add(new FishCount("karp", 2)); legacy.collection.Add(new FishCount("karp", 3));
                legacy.quests.Add(new FishingQuest { required = new System.Collections.Generic.List<FishCount> { new FishCount("karp", 1) } });
                FishingSession.MigrateCarp(legacy);
                Check(FishingSave.Count(legacy.inventory,"sterlyad") == 2 && FishingSave.Count(legacy.collection,"sterlyad") == 3 && legacy.quests[0].required[0].id == "sterlyad", "old catches, collection and quests migrate without reset");
                Check(ColorDistance(FishingScenery.SkyColor(23.999f), FishingScenery.SkyColor(0)) < .001f, "sky continuous at midnight");
                cloudStart = scenery.Clouds[0].anchoredPosition; waterStart = scenery.WaterOffset;
                wait = EditorApplication.timeSinceStartup; step = 1;
                SessionState.SetInt("TsumiValidationStep", 1);
                SessionState.SetFloat("TsumiCloudStart", cloudStart.x);
                SessionState.SetFloat("TsumiWaterStart", waterStart);
            }
            else if (step == 1 && EditorApplication.timeSinceStartup - wait > .5)
            {
                Check(scenery.Clouds[0].anchoredPosition.x > cloudStart.x && scenery.WaterOffset > waterStart, "clouds and water move right");
                Check(scenery.Clouds[0].anchoredPosition.x-cloudStart.x > scenery.WaterOffset-waterStart, "water moves slower than clouds");
                session.Paused = true; scenery.ApplyTime(12);
                Check(scenery.Sun.gameObject.activeSelf && !scenery.Moon.gameObject.activeSelf, "sun in daytime");
                Screenshot("day");
                scenery.ApplyTime(23);
                Check(!scenery.Sun.gameObject.activeSelf && scenery.Moon.gameObject.activeSelf, "moon at night");
                Screenshot("night");
                foreach (var fish in session.catalog.fish) session.Catch(fish);
                Open("inventory"); Screenshot("inventory");
                Open("collection"); Screenshot("collection");
                Open("shop"); Screenshot("shop");
                Open("pause"); Screenshot("pause");
                Check(GameObject.Find("×").GetComponent<Image>().sprite == session.catalog.closeIcon, "fish-shaped close button");
                Open("");
                var mini = UnityEngine.Object.FindFirstObjectByType<FishingMinigame>(); mini.Begin(session.catalog.Find("sterlyad"), _ => {});
                Screenshot("minigame"); mini.Cancel();
                Check(!error, "no runtime errors"); End("SUCCESS", 0);
            }
        }
        catch (Exception ex) { End(ex.ToString(), 1); }
    }
    static float ColorDistance(Color a,Color b) => Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b);
    static void Screenshot(string name)
    {
        var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        var camera = Camera.main;
        var oldTarget = camera.targetTexture;
        var rt = RenderTexture.GetTemporary(1920,1080,24);
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
        camera.targetTexture = rt; Canvas.ForceUpdateCanvases(); camera.Render();
        var old = RenderTexture.active; RenderTexture.active = rt;
        var texture = new Texture2D(1920,1080,TextureFormat.RGB24,false);
        texture.ReadPixels(new Rect(0,0,1920,1080),0,0); texture.Apply();
        File.WriteAllBytes("C:/Temp/opencode/tsumi-"+name+".png",texture.EncodeToPNG());
        RenderTexture.active=old;camera.targetTexture=oldTarget;
        canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.worldCamera=null;
        RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(texture);
    }
    static void End(string text,int code)
    {
        File.AppendAllText(Result,text+"\n");SessionState.SetBool("TsumiValidation",false);
        EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)SessionState.GetInt("TsumiOldPlayOptions", 0);
        EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool("TsumiOldPlayEnabled", false);
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;
        if(session){session.ReturnToMenu();session.enabled=false;}
        EditorApplication.Exit(code);
    }
    static bool TrueForAll<T>(this T[] items, Predicate<T> test) => Array.TrueForAll(items,test);
}

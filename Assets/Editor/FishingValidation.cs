using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class FishingValidation
{
    static double began;
    static int phase;
    static float minute;
    static FishingSession session;
    static FishingInterface ui;
    static readonly string Result = "C:/Temp/opencode/fishing-validation.txt";
    static bool runtimeError;

    static FishingValidation()
    {
        if (SessionState.GetBool("FishingValidation", false)) Attach();
    }

    public static void Run()
    {
        SessionState.SetBool("FishingValidation", true);
        EditorSceneManager.OpenScene("Assets/Scenes/FishingPrototype.unity");
        Attach();
        EditorApplication.isPlaying = true;
    }

    static void Attach()
    {
        began = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Tick; EditorApplication.update += Tick;
        Application.logMessageReceived -= Log; Application.logMessageReceived += Log;
    }

    static void Log(string text, string trace, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Error) { runtimeError = true; File.AppendAllText(Result, text + "\n" + trace + "\n"); }
    }

    static void Require(bool condition, string label)
    {
        if (!condition) throw new Exception("FAILED: " + label);
        File.AppendAllText(Result, "PASS: " + label + "\n");
    }

    static void Open(string page) => typeof(FishingInterface).GetMethod("Open", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, new object[] { page });

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup - began > 90) { End("FAIL: timeout", 1); return; }
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (phase == 0)
            {
                session = UnityEngine.Object.FindFirstObjectByType<FishingSession>();
                ui = UnityEngine.Object.FindFirstObjectByType<FishingInterface>();
                if (!session || !ui || !UnityEngine.Object.FindFirstObjectByType<Canvas>()) return;
                FishingStorage.TestDirectory = "C:/Temp/opencode/fishing-test-" + Guid.NewGuid().ToString("N");
                File.WriteAllText(Result, "Fishing Cat runtime validation\n");
                Require(!runtimeError, "scene boots without exceptions");
                session.StartGame(true);
                Require(session.Data.money == 0 && session.Data.worms == 5 && session.Data.day == 1, "new profile: 0 coins, 5 worms, day 1");
                Require(session.Data.quests.Count == 3, "three generated quests");
                for(int h=0;h<24;h++) Require(Array.Exists(session.catalog.fish, f=>f.IsActive(h)), "fish available at hour " + h);
                Require(Mathf.Approximately(session.WaitMultiplier(), 1f/3), "worm speed");
                session.ConsumeBite(); Require(session.Data.worms == 4, "worm consumed on bite");
                session.Data.worms = 1; session.ConsumeBite(); Require(session.Data.bait == BaitChoice.None && session.WaitMultiplier() == 1, "fallback without bait");
                Require(!session.Buy(1,0,0), "purchase without money rejected");
                session.Catch(session.catalog.fish[0]);
                Require(FishingSave.Count(session.Data.inventory,"karas")==1 && FishingSave.Count(session.Data.collection,"karas")==1,"catch updates inventory and collection");
                Require(session.Sell(new System.Collections.Generic.Dictionary<string,int>{{"karas",1}}),"sell fish");
                Require(session.Data.money==10 && FishingSave.Count(session.Data.collection,"karas")==1,"collection survives sale");
                Require(!session.Sell(new System.Collections.Generic.Dictionary<string,int>{{"karas",1}}),"overselling rejected");
                Require(session.Buy(5,0,0) && session.Data.money==0 && session.Data.worms==5,"buy worms");
                session.Data.money = 60; Require(session.Buy(0,1,1),"buy lure and groundbait");
                session.SetBait(BaitChoice.Lure); Require(session.WaitMultiplier()==.5f,"reusable lure speed");
                Require(session.ActivateGroundbait() && session.Data.boostedBites==5,"groundbait activated");
                Require(!session.ActivateGroundbait() && Mathf.Approximately(session.WaitMultiplier(),.35f),"groundbait does not stack and speeds lure");
                session.ConsumeBite(); Require(session.Data.boostedBites==4 && session.Data.ownsLure,"lure survives bite");
                var q=session.Data.quests[0]; int basePrice=0;
                foreach(var item in q.required) { FishingSave.Add(session.Data.inventory,item.id,item.count); basePrice+=session.catalog.Find(item.id).sellPrice*item.count; }
                int balance=session.Data.money;
                Require(q.money>basePrice && session.Exchange(0) && session.Data.money==balance+q.money,"quest exchange and premium reward");
                Require(session.Data.quests.Count==3 && session.Data.quests[0]!=q,"quest replacement");
                session.Save(); var loaded=FishingStorage.Load(); Require(loaded!=null && loaded.money==session.Data.money,"save round trip");
                foreach(var page in new[]{"inventory","collection","quests","shop","settings","pause","main",""}) Open(page);
                Require(!runtimeError,"all interface pages open");
                Open("pause"); minute=session.Data.minute; phase=1; began=EditorApplication.timeSinceStartup;
            }
            else if(phase==1 && EditorApplication.timeSinceStartup-began>.25)
            {
                Require(session.Data.minute==minute,"clock stops in open window");
                Open(""); minute=session.Data.minute; began=EditorApplication.timeSinceStartup; phase=2;
            }
            else if(phase==2 && EditorApplication.timeSinceStartup-began>.25)
            {
                Require(session.Data.minute>minute,"clock runs in gameplay");
                var mini=UnityEngine.Object.FindFirstObjectByType<FishingMinigame>(); mini.Begin(session.catalog.fish[0], _=>{});
                Require(GameObject.Find("Fishing minigame")!=null,"minigame opens"); mini.Cancel();
                var json=File.ReadAllText(FishingStorage.SavePath);
                Require(!json.Contains("size") && !json.Contains("length"),"no fish size stored");
                session.Save(); File.WriteAllText(FishingStorage.SavePath,"broken");
                Require(FishingStorage.Load()!=null,"backup recovers corrupted save");
                Require(!runtimeError,"no runtime errors");
                End("SUCCESS",0);
            }
        }
        catch(Exception ex) { End(ex.ToString(),1); }
    }

    static void End(string message,int code)
    {
        File.AppendAllText(Result,message+"\n"); SessionState.SetBool("FishingValidation",false);
        EditorApplication.update-=Tick; Application.logMessageReceived-=Log;
        if(session) { session.ReturnToMenu(); session.enabled=false; }
        EditorApplication.Exit(code);
    }

    public static void BuildWindows()
    {
        FishingPrototypeSetup.Prepare();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes=new[]{"Assets/Scenes/FishingPrototype.unity"},
            locationPathName="Builds/Windows/FishingCat.exe",target=BuildTarget.StandaloneWindows64,
            options=BuildOptions.None
        });
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Windows build failed: "+report.summary.result);
        Debug.Log("FISHING_WINDOWS_BUILD_SUCCESS");
    }
}

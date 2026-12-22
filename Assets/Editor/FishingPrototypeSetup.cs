using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FishingPrototypeSetup
{
    const string Root = "Assets/Prototype";
    const string ScenePath = "Assets/Scenes/FishingPrototype.unity";

    [MenuItem("Fishing Cat/Prepare Prototype")]
    public static void Prepare()
    {
        Directory.CreateDirectory(Root + "/Sprites"); Directory.CreateDirectory(Root + "/Fish");
        AssetDatabase.Refresh();
        var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>(Root + "/GameCatalog.asset");
        if (!catalog)
        {
            catalog = ScriptableObject.CreateInstance<GameCatalog>();
            AssetDatabase.CreateAsset(catalog, Root + "/GameCatalog.asset");
        }
        if (!catalog.sun) catalog.sky = Assign(catalog.sky, "sky", DrawSky);
        catalog.water = Assign(catalog.water, "water", DrawWater);
        catalog.distantShore = Assign(catalog.distantShore, "shore", DrawShore);
        catalog.pier = Assign(catalog.pier, "pier", DrawPier);
        catalog.cat = Assign(catalog.cat, "cat", DrawCat);
        if (!catalog.sun) catalog.foreground = Assign(catalog.foreground, "foreground", DrawGrass);
        catalog.bobber = Assign(catalog.bobber, "bobber", DrawBobber);
        catalog.worm = Assign(catalog.worm, "worm", DrawWorm);
        catalog.lure = Assign(catalog.lure, "lure", DrawLure);
        catalog.groundbait = Assign(catalog.groundbait, "groundbait", DrawGroundbait);
        if (!catalog.music) catalog.music = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/relaxtune1.ogg");
        if (!catalog.castSound) catalog.castSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/cast.ogg");
        if (!catalog.biteSound) catalog.biteSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bite.ogg");
        if (!catalog.catchSound) catalog.catchSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/catch.ogg");
        if (catalog.fish == null || catalog.fish.Length != 8)
        {
            catalog.fish = new[]
            {
                Fish("karas", "Карась", "Неприхотливый обитатель тихих заводей.", 10, 50, 0.12f, FishRarity.Common, FishMovement.Calm, new Color(.71f,.64f,.4f), new HourRange(5,23)),
                Fish("plotva", "Плотва", "Серебристая стайная рыбка с красными плавниками.", 12, 45, .2f, FishRarity.Common, FishMovement.SmallSteps, new Color(.7f,.76f,.72f), new HourRange(6,20)),
                Fish("okun", "Окунь", "Полосатый любитель коротких погонь.", 18, 35, .3f, FishRarity.Common, FishMovement.Bursts, new Color(.51f,.64f,.4f), new HourRange(4,22)),
                Fish("leshch", "Лещ", "Осторожный гость, предпочитающий глубину.", 28, 25, .22f, FishRarity.Uncommon, FishMovement.Bottom, new Color(.65f,.7f,.65f), new HourRange(18,9)),
                Fish("karp", "Карп", "Сильная рыба, любящая тёплую спокойную воду.", 40, 20, .3f, FishRarity.Uncommon, FishMovement.Wide, new Color(.68f,.53f,.31f), new HourRange(5,11), new HourRange(17,23)),
                Fish("shchuka", "Щука", "Терпеливая хищница, скрывающаяся в камышах.", 65, 12, .43f, FishRarity.Rare, FishMovement.DashPause, new Color(.37f,.54f,.4f), new HourRange(6,11), new HourRange(17,22)),
                Fish("som", "Сом", "Усатый великан выходит на охоту ночью.", 90, 10, .4f, FishRarity.Rare, FishMovement.Heavy, new Color(.4f,.44f,.42f), new HourRange(22,5)),
                Fish("golden", "Золотой карась", "Говорят, его чешуя хранит солнечный свет.", 150, 1, .4f, FishRarity.Legendary, FishMovement.Unpredictable, new Color(.95f,.71f,.22f), new HourRange(0,24))
            };
        }
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0,0,-10); camera.GetComponent<Camera>().orthographic = true;
            camera.GetComponent<Camera>().backgroundColor = new Color(.65f,.78f,.77f);
            var bootstrap = new GameObject("Fishing Cat").AddComponent<FishingBootstrap>(); bootstrap.catalog = catalog;
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.companyName = "FishingCat"; PlayerSettings.productName = "Fishing Cat";
        PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = false;
        AssetDatabase.SaveAssets();
        Debug.Log("Fishing Cat: prototype prepared. Open Assets/Scenes/FishingPrototype.unity and press Play.");
    }

    static FishData Fish(string id, string name, string description, int price, int weight, float difficulty, FishRarity rarity, FishMovement movement, Color color, params HourRange[] hours)
    {
        string path = Root + "/Fish/" + id + ".asset";
        var fish = AssetDatabase.LoadAssetAtPath<FishData>(path);
        if (fish) return fish;
        fish = ScriptableObject.CreateInstance<FishData>();
        fish.id = id; fish.displayName = name; fish.description = description; fish.sellPrice = price;
        fish.weight = weight; fish.difficulty = difficulty; fish.rarity = rarity; fish.movement = movement; fish.activeHours = hours;
        fish.icon = Assign(null, "fish_" + id, p => DrawFish(p, color, id));
        AssetDatabase.CreateAsset(fish, path); return fish;
    }

    static Sprite Assign(Sprite current, string name, Action<Paint> draw)
    {
        if (current) return current;
        string path = Root + "/Sprites/" + name + ".png";
        if (!File.Exists(path))
        {
            var paint = new Paint(512, 512); draw(paint);
            File.WriteAllBytes(path, paint.Texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(paint.Texture);
        }
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static readonly Color Ink = new Color(.23f,.27f,.25f);
    static void DrawSky(Paint p)
    {
        p.Gradient(new Color(.65f,.81f,.82f), new Color(.92f,.9f,.77f));
        p.Ellipse(390,105,43,43,new Color(.99f,.89f,.63f));
        p.Ellipse(100,110,65,16,new Color(.96f,.95f,.87f,.65f));
        p.Ellipse(240,65,75,12,new Color(.96f,.95f,.87f,.55f));
    }
    static void DrawWater(Paint p)
    {
        p.Gradient(new Color(.53f,.73f,.72f),new Color(.38f,.62f,.64f));
        var rng = new System.Random(17);
        for(int i=0;i<100;i++) { int x=rng.Next(512),y=rng.Next(512); p.Line(x,y,x+rng.Next(10,65),y,1,new Color(.8f,.86f,.76f,.5f)); }
    }
    static void DrawShore(Paint p)
    {
        p.Polygon(new Color(.49f,.62f,.52f), new Vector2(0,440),new Vector2(0,230),new Vector2(55,210),new Vector2(110,280),new Vector2(180,300),new Vector2(250,320),new Vector2(340,200),new Vector2(430,185),new Vector2(512,260),new Vector2(512,440));
        for(int i=0;i<13;i++) { float x=i*43; p.Line(x,340,x+8,170,5,Ink); p.Polygon(new Color(.36f,.51f,.43f),new Vector2(x-30,310),new Vector2(x+8,125),new Vector2(x+48,310)); }
        p.Line(0,435,512,435,3,Ink);
    }
    static void DrawPier(Paint p)
    {
        p.Polygon(new Color(.61f,.48f,.33f),new Vector2(0,130),new Vector2(480,130),new Vector2(512,350),new Vector2(0,450));
        for(int y=140;y<450;y+=47) p.Line(0,y,512,y-20,3,Ink);
        p.Line(470,135,500,350,5,Ink); p.Line(500,350,0,450,5,Ink);
    }
    static void DrawCat(Paint p)
    {
        Color fur=new Color(.79f,.67f,.46f), light=new Color(.91f,.8f,.58f);
        p.Line(325,405,430,400,44,Ink); p.Line(430,400,455,350,44,Ink);
        p.Line(325,405,430,400,35,fur); p.Line(430,400,455,350,35,fur);
        p.Ellipse(235,335,132,142,Ink); p.Ellipse(235,333,125,136,fur);
        p.Ellipse(240,190,115,98,Ink); p.Ellipse(240,190,109,92,fur);
        p.Polygon(Ink,new Vector2(140,160),new Vector2(145,75),new Vector2(205,125));
        p.Polygon(fur,new Vector2(147,154),new Vector2(151,88),new Vector2(196,126));
        p.Polygon(Ink,new Vector2(278,120),new Vector2(330,76),new Vector2(340,160));
        p.Polygon(fur,new Vector2(290,122),new Vector2(325,89),new Vector2(333,151));
        p.Ellipse(234,323,75,103,light);
        p.Polygon(new Color(.44f,.52f,.35f),new Vector2(107,157),new Vector2(375,157),new Vector2(342,181),new Vector2(125,181));
        p.Polygon(new Color(.44f,.52f,.35f),new Vector2(154,154),new Vector2(178,95),new Vector2(294,95),new Vector2(322,154));
        p.Line(164,141,310,141,5,Ink);
        p.Line(130,271,165,245,4,Ink); p.Line(322,258,345,279,4,Ink);
        for(int i=0;i<3;i++) p.Line(205+i*29,215,212+i*29,245,3,new Color(.5f,.39f,.27f));
    }
    static void DrawGrass(Paint p)
    {
        var rng=new System.Random(7);
        for(int i=0;i<50;i++)
        {
            int x=i<25?rng.Next(0,65):rng.Next(420,512), y=rng.Next(80,400);
            p.Line(x,512,x+rng.Next(-30,30),y,3,new Color(.29f,.42f,.31f));
        }
    }
    static void DrawBobber(Paint p)
    {
        p.Line(256,80,256,230,18,Ink); p.Ellipse(256,300,75,130,Ink);
        p.Ellipse(256,300,65,120,new Color(.94f,.87f,.66f)); p.Ellipse(256,245,60,55,new Color(.75f,.32f,.25f));
    }
    static void DrawWorm(Paint p)
    {
        Color c=new Color(.74f,.43f,.39f);
        Vector2 prev=new Vector2(115,375);
        for(int i=0;i<60;i++) { float t=i/59f; var next=new Vector2(115+t*280+Mathf.Sin(t*10)*45,375-t*250); p.Line(prev.x,prev.y,next.x,next.y,35,Ink); p.Line(prev.x,prev.y,next.x,next.y,27,c); prev=next; }
    }
    static void DrawLure(Paint p)
    {
        p.Ellipse(240,230,80,145,Ink); p.Ellipse(240,230,72,136,new Color(.76f,.41f,.3f));
        p.Ellipse(225,160,20,20,new Color(.95f,.88f,.7f)); p.Ellipse(225,160,8,8,Ink);
        p.Line(245,370,245,425,8,Ink); p.Line(245,425,310,420,8,Ink); p.Line(310,420,325,380,8,Ink);
    }
    static void DrawGroundbait(Paint p)
    {
        p.Polygon(Ink,new Vector2(135,85),new Vector2(370,85),new Vector2(355,420),new Vector2(150,420));
        p.Polygon(new Color(.76f,.65f,.41f),new Vector2(145,95),new Vector2(360,95),new Vector2(345,410),new Vector2(160,410));
        p.Ellipse(255,255,80,80,new Color(.91f,.84f,.62f));
        p.Ellipse(255,255,51,25,Ink); p.Polygon(Ink,new Vector2(300,255),new Vector2(335,225),new Vector2(335,285));
    }
    static void DrawFish(Paint p,Color color,string id)
    {
        float ry=id=="shchuka"?65:100;
        p.Polygon(Ink,new Vector2(355,256),new Vector2(470,150),new Vector2(470,362));
        p.Polygon(color,new Vector2(360,256),new Vector2(460,169),new Vector2(460,343));
        p.Polygon(Ink,new Vector2(210,205),new Vector2(300,105),new Vector2(330,225));
        p.Ellipse(235,256,175,ry,Ink);p.Ellipse(235,256,168,ry-7,color);
        p.Ellipse(125,234,25,25,new Color(.95f,.91f,.76f));p.Ellipse(121,234,12,12,Ink);
        p.Line(170,200,180,305,4,Ink);p.Line(65,275,106,275,3,Ink);
        if(id=="okun") for(int i=0;i<4;i++) p.Line(210+i*35,180,225+i*35,325,9,new Color(.3f,.4f,.25f,.6f));
        if(id=="som") {p.Line(85,270,30,330,3,Ink);p.Line(90,270,35,370,3,Ink);}
    }

    public class Paint
    {
        public readonly Texture2D Texture;
        readonly int w,h;
        Color[] pixels;
        public Paint(int w,int h) {this.w=w;this.h=h;Texture=new Texture2D(w,h,TextureFormat.RGBA32,false);pixels=new Color[w*h];}
        void Dot(int x,int y,Color color)
        {
            if(x<0||y<0||x>=w||y>=h)return;
            int i=(h-1-y)*w+x; Color old=pixels[i];
            float a=color.a+old.a*(1-color.a);
            pixels[i]=a<=0?Color.clear:new Color((color.r*color.a+old.r*old.a*(1-color.a))/a,(color.g*color.a+old.g*old.a*(1-color.a))/a,(color.b*color.a+old.b*old.a*(1-color.a))/a,a);
        }
        void Apply(){Texture.SetPixels(pixels);Texture.Apply();}
        public void Gradient(Color top,Color bottom)
        {
            for(int y=0;y<h;y++)for(int x=0;x<w;x++) {Color c=Color.Lerp(top,bottom,y/(float)h); float grain=((x*37+y*71)%19-9)*.0015f;c.r+=grain;c.g+=grain;c.b+=grain;Dot(x,y,c);} Apply();
        }
        public void Ellipse(float cx,float cy,float rx,float ry,Color color)
        {
            for(int y=Mathf.FloorToInt(cy-ry);y<=cy+ry;y++)for(int x=Mathf.FloorToInt(cx-rx);x<=cx+rx;x++)if(Mathf.Pow((x-cx)/rx,2)+Mathf.Pow((y-cy)/ry,2)<=1)Dot(x,y,color); Apply();
        }
        public void Line(float x1,float y1,float x2,float y2,float thickness,Color color)
        {
            Vector2 a=new Vector2(x1,y1),b=new Vector2(x2,y2),d=b-a;
            float sq=d.sqrMagnitude;
            for(int y=Mathf.FloorToInt(Mathf.Min(y1,y2)-thickness);y<=Mathf.Max(y1,y2)+thickness;y++)
            for(int x=Mathf.FloorToInt(Mathf.Min(x1,x2)-thickness);x<=Mathf.Max(x1,x2)+thickness;x++)
            {float t=sq>0?Mathf.Clamp01(Vector2.Dot(new Vector2(x,y)-a,d)/sq):0;if(Vector2.Distance(new Vector2(x,y),a+d*t)<=thickness/2)Dot(x,y,color);} Apply();
        }
        public void Polygon(Color color,params Vector2[] points)
        {
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                bool inside=false;
                for(int i=0,j=points.Length-1;i<points.Length;j=i++)if((points[i].y>y)!=(points[j].y>y)&&x<(points[j].x-points[i].x)*(y-points[i].y)/(points[j].y-points[i].y)+points[i].x)inside=!inside;
                if(inside)Dot(x,y,color);
            }Apply();
        }
    }
}

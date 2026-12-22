using System;
using UnityEditor;
using UnityEngine;

public static class TsumiArtSetup
{
    const string Art = "Assets/Art/Tsumi/";

    [MenuItem("Fishing Cat/Apply Tsumi Art")]
    public static void Apply()
    {
        AssetDatabase.Refresh();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Tsumi" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            var textureSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            textureSettings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(textureSettings);
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.spriteBorder = path.EndsWith("window.PNG", StringComparison.OrdinalIgnoreCase) ? new Vector4(160,160,160,160) : Vector4.zero;
            importer.SaveAndReimport();
        }
        var catalog = AssetDatabase.LoadAssetAtPath<GameCatalog>("Assets/Prototype/GameCatalog.asset");
        if (!catalog) throw new Exception("GameCatalog not found");
        catalog.sky = null; catalog.foreground = null;
        catalog.cat = Sprite("cat"); catalog.pier = Sprite("pier"); catalog.distantShore = Sprite("shore");
        catalog.water = Sprite("water"); catalog.bobber = Sprite("bobber"); catalog.worm = Sprite("worm");
        catalog.artificialBait = Sprite("artificial_bait"); catalog.grassFront = Sprite("grass-front"); catalog.groundbait = Sprite("lure");
        catalog.sun = Sprite("sun"); catalog.moon = Sprite("moon");
        catalog.clouds = new[] { Sprite("cloud_1"), Sprite("cloud_2"), Sprite("cloud_3") };
        catalog.rodCast = Sprite("fishing_rod_cast"); catalog.rodIdle = Sprite("fishing_rod_idle");
        catalog.window = Sprite("window"); catalog.cell = Sprite("cell"); catalog.closeIcon = Sprite("cross");
        catalog.menuIcon = Sprite("menu_icon"); catalog.shopIcon = Sprite("shop_icon");
        catalog.inventoryIcon = Sprite("inventory_icon"); catalog.tasksIcon = Sprite("tasks_icon");
        catalog.interfaceFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Gnocchi/Gnocchi-Regular.ttf");
        catalog.catCastSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/cat_meow_throw.mp3");
        catalog.catCatchSound = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/cat_meow_catch.mp3");
        if (!catalog.interfaceFont) throw new Exception("Gnocchi font not imported");
        var fontImporter = (TrueTypeFontImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(catalog.interfaceFont));
        fontImporter.fontTextureCase = FontTextureCase.Dynamic;
        fontImporter.fontNames = new[] { "Gnocchi", "Arial" }; // Missing mathematical symbols use a fallback.
        fontImporter.SaveAndReimport();
        var shader = Shader.Find("FishingCat/EnvironmentMultiply");
        if (!shader) throw new Exception("EnvironmentMultiply shader missing");
        string materialPath = "Assets/Art/Tsumi/EnvironmentMultiply.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
        catalog.environmentMultiply = material;
        foreach (var fish in catalog.fish)
        {
            if (fish.id == "karp" || fish.id == "sterlyad")
            {
                fish.id = "sterlyad"; fish.displayName = "Стерлядь";
                fish.description = "Редкая донная рыба с острым носом. Быстрые смены глубины требуют точного вываживания.";
                fish.rarity = FishRarity.Rare; fish.weight = 4; fish.sellPrice = 120; fish.difficulty = .92f;
                fish.movement = FishMovement.Sterlet;
                fish.activeHours = new[] { new HourRange(4, 9), new HourRange(19, 24) };
            }
            if (fish.id == "golden")
            {
                fish.displayName = "Золотая рыбка";
                fish.description = "Солнечный огонёк с длинным пышным хвостом. Редкая удача для терпеливого рыбака.";
            }
            fish.icon = Sprite("fish_" + fish.id); EditorUtility.SetDirty(fish);
        }
        EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
        Debug.Log("TSUMI_ART_APPLIED");
    }

    static Sprite Sprite(string name)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".PNG");
        if (!sprite) throw new Exception("Missing sprite: " + name);
        return sprite;
    }
}

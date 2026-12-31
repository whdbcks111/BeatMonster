using System;
using System.IO;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

// 동작별 그림을 따로 교체할 수 있게 둔다. 충돌하는 색을 지정한 그림만 채도를 낮춘다.
[ScriptedImporter(5, "bmcolors")]
public sealed class ProjectilePaletteImporter : ScriptedImporter
{
    [Serializable] private class Palette { public Band[] colors = null; }

    [Serializable] private class Band
    {
        public string source = null, name = null;
        public float hue = 0, radius = 0;
    }

    public override void OnImportAsset(AssetImportContext context)
    {
        // Unity는 대표 에셋의 이름을 파일명으로 바꾼다. 모든 그림의 이름을 유지한다.
        var source = new TextAsset(File.ReadAllText(context.assetPath));
        context.AddObjectToAsset("palette", source);
        context.SetMainObject(source);
        var palette = JsonUtility.FromJson<Palette>(source.text);
        var folder = Path.GetDirectoryName(context.assetPath)?.Replace('\\', '/');
        foreach (var band in palette.colors)
        {
            var path = $"{folder}/Journey/{band.source}.png";
            Texture2D image;
            if (band.radius <= 0)
            {
                // 그림 칸만 나누는 경우에는 원화의 투명한 가장자리와 필터 설정도 가져온다.
                context.DependsOnArtifact(path);
                var original = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (!original) throw new InvalidDataException(path);
                image = Instantiate(original);
            }
            else
            {
                context.DependsOnSourceAsset(path);
                image = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                if (!image.LoadImage(File.ReadAllBytes(path))) throw new InvalidDataException(path);
                var pixels = image.GetPixels32();
                for (var i = 0; i < pixels.Length; i++) pixels[i] = Soften(pixels[i], band.hue, band.radius);
                image.SetPixels32(pixels);
                image.Apply(false, true);
            }
            image.name = string.IsNullOrEmpty(band.name) ? band.source : band.name;
            context.AddObjectToAsset(image.name, image);
        }
    }

    // 채도가 낮은 금속, 선과 반사광을 남긴다. 회색을 섞어도 원래 색상과 명암은 유지한다.
    internal static Color32 Soften(Color32 pixel, float hue, float radius)
    {
        if (pixel.a == 0 || radius <= 0) return pixel;
        Color.RGBToHSV(pixel, out var h, out var saturation, out var value);
        var distance = Mathf.Abs(Mathf.DeltaAngle(hue, h * 360));
        if (distance >= radius || value <= .30f || saturation <= .25f) return pixel;

        var weight = Mathf.InverseLerp(radius, radius * .6f, distance) * Mathf.InverseLerp(.30f, .55f, value);
        var amount = .84f * Mathf.SmoothStep(0, 1, weight) * (1 - .25f / saturation);
        Color source = pixel;
        var gray = source.grayscale;
        Color32 result = Color.Lerp(source, new Color(gray, gray, gray, source.a), amount);
        result.a = pixel.a;
        return result;
    }
}

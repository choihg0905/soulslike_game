using UnityEditor;
using UnityEngine;

/// <summary>
/// 도트 그래픽 PNG를 스프라이트로 자동 설정합니다 (처음 임포트될 때만 적용).
///  - Assets/GameAssets   : 필드·아이템·투사체·이펙트 → 피벗 중앙
///  - Assets/PlayerAssets : 플레이어 프레임(48x48) → 피벗 발밑
///  - Assets/BossAssets   : 보스 프레임(192x192)  → 피벗 발밑
/// 공통: Sprite(Single), Point 필터, 압축 없음, 밉맵 끔, PPU 32
/// </summary>
public class PixelArtImporter : AssetPostprocessor
{
    const string GameRoot = "Assets/GameAssets";
    const string PlayerRoot = "Assets/PlayerAssets";
    const string BossRoot = "Assets/BossAssets";
    const float PixelsPerUnit = 32f;

    // 48x48 캔버스, 발 밑면이 아래에서 10px 위
    static readonly Vector2 PlayerFeetPivot = new Vector2(0.5f, 10f / 48f);
    // 192x192 캔버스, 발 밑면이 아래에서 63px 위
    static readonly Vector2 BossFeetPivot = new Vector2(0.5f, 63f / 192f);

    void OnPreprocessTexture()
    {
        bool isGame = assetPath.StartsWith(GameRoot);
        bool isPlayer = assetPath.StartsWith(PlayerRoot);
        bool isBoss = assetPath.StartsWith(BossRoot);
        if (!isGame && !isPlayer && !isBoss) return;
        if (!assetImporter.importSettingsMissing) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        if (isPlayer || isBoss)
        {
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = isPlayer ? PlayerFeetPivot : BossFeetPivot;
        }
        else
        {
            settings.spriteAlignment = (int)SpriteAlignment.Center;
        }
        importer.SetTextureSettings(settings);
    }
}

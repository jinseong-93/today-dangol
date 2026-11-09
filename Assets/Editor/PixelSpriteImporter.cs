using UnityEditor;
using UnityEngine;

namespace TodayDangol.EditorTools
{
    /// <summary>
    /// Resources/Sprites 아래 도트 이미지를 가져올 때 번지지 않게 설정한다.
    /// (점 필터, 압축 없음, 밉맵 없음, 2의 거듭제곱 크기로 늘리지 않음)
    /// </summary>
    public class PixelSpriteImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Sprites/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 48;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.isReadable = false;
            // v6 카페 배경(2026-11-09)은 원본 해상도라 세로 2316px까지 — 기본 상한 2048이면 몰래 줄어 크기 계산이 어긋남
            ti.maxTextureSize = 4096;
        }
    }
}

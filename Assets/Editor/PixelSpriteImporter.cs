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
        }
    }
}

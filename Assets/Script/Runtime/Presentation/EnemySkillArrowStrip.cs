using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

// One editable Image, many aspect-correct arrow tiles; no cloned UI nodes or layout resets.
[AddComponentMenu("浮生六阶/UI/技能预警重复箭头")]
public sealed class EnemySkillArrowStrip : Image
{
    [Min(.1f), SerializeField, Tooltip("箭头中心之间的世界距离。")]
    float arrowSpacing = 2;
    [Min(.05f), SerializeField, Tooltip("箭头图片的世界高度，宽度按图片原比例计算。")]
    float arrowHeight = .65f;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var source = overrideSprite != null ? overrideSprite : sprite;
        if (source == null) return;
        var rect = rectTransform.rect;
        var scale = rectTransform.lossyScale;
        float sx = Mathf.Max(.00001f, Mathf.Abs(scale.x));
        float sy = Mathf.Max(.00001f, Mathf.Abs(scale.y));
        float h = Mathf.Min(arrowHeight / sy, rect.height * .8f);
        float w = h * sy / sx * source.rect.width / Mathf.Max(1, source.rect.height);
        float spacing = Mathf.Max(arrowSpacing / sx, w * 1.1f);
        if (w <= 0 || h <= 0 || rect.width <= 0) return;
        var uv = DataUtility.GetOuterUV(source);
        int count = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0, rect.width - w) / spacing) + 1, 1, 512);
        float first = rect.center.x - (count - 1) * spacing * .5f;
        for (int i = 0; i < count; i++)
        {
            float center = first + i * spacing;
            float left = Mathf.Max(rect.xMin, center - w * .5f);
            float right = Mathf.Min(rect.xMax, center + w * .5f);
            float u0 = Mathf.Lerp(uv.x, uv.z, (left - center + w * .5f) / w);
            float u1 = Mathf.Lerp(uv.x, uv.z, (right - center + w * .5f) / w);
            int index = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, rect.center.y - h * .5f), color, new Vector2(u0, uv.y));
            mesh.AddVert(new Vector3(left, rect.center.y + h * .5f), color, new Vector2(u0, uv.w));
            mesh.AddVert(new Vector3(right, rect.center.y + h * .5f), color, new Vector2(u1, uv.w));
            mesh.AddVert(new Vector3(right, rect.center.y - h * .5f), color, new Vector2(u1, uv.y));
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index + 2, index + 3, index);
        }
    }
}

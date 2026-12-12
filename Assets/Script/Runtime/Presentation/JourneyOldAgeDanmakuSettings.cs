using System;
using UnityEngine;

[Serializable]
public sealed class JourneyLifeMemory
{
    [InspectorName("时期")] public LifeStage stage;
    [InspectorName("上排文案"), TextArea] public string firstLine;
    [InspectorName("下排文案"), TextArea] public string secondLine;
    [InspectorName("默认品质")] public string fallbackTrait;
    [InspectorName("战胜的心魔")] public string opponent;
}

[CreateAssetMenu(menuName = "浮生六阶/老年期回顾弹幕")]
public sealed class JourneyOldAgeDanmakuSettings : ScriptableObject
{
    [InspectorName("开场等待（秒）"), Min(0)] public float startDelay = 1;
    [InspectorName("回顾组间隔（秒）"), Min(.3f)] public float pairInterval = 2;
    [InspectorName("两条错开（秒）"), Min(0)] public float lineDelay = .2f;
    [InspectorName("回顾速度（像素/秒）"), Min(50)] public float memorySpeed = 420;
    [InspectorName("整体速度倍率"), Range(.1f, 2)] public float speedMultiplier = 1;
    [InspectorName("墓碑行走占路程比例"), Range(.01f, .25f)] public float farewellRoutePortion = .05f;
    [InspectorName("人生回顾")] public JourneyLifeMemory[] memories;
    [InspectorName("祝愿弹幕总条数"), Range(0, 500)] public int crowdCount = 60;
    [InspectorName("祝愿发射间隔（秒）"), Min(.03f)] public float crowdInterval = .25f;
    [InspectorName("同屏最多条数（密集度）"), Range(1, 80)] public int maxConcurrent = 18;
    [InspectorName("祝愿行数"), Range(2, 12)] public int crowdRows = 7;
    [InspectorName("祝愿速度（像素/秒）")] public Vector2 crowdSpeed = new Vector2(210, 290);
    [InspectorName("同一行文字间距"), Min(0)] public float horizontalGap = 70;
    [InspectorName("最后一句速度（像素/秒）"), Min(50)] public float finalSpeed = 270;
    [InspectorName("最后一句颜色")] public Color finalColor = new Color32(185, 133, 75, 255);
    [InspectorName("输入最多字数"), Range(1, 120)] public int maxInputCharacters = 40;
    [InspectorName("祝愿弹幕文案"), TextArea] public string[] wishes;

    public static JourneyOldAgeDanmakuSettings Load() => Resources.Load<JourneyOldAgeDanmakuSettings>("JourneyOldAgeDanmakuSettings");
}

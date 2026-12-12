using System;
using UnityEngine;

public enum PlayerSkillFlight { Straight, Lob, Drop }

[Serializable]
public class PlayerSkillDefinition
{
    public string routeId;
    public LifeStage stage;
    public Sprite[] frames;
    [Min(.01f)] public float frameSeconds = .1f;
    [Min(0), Tooltip("从0开始；2表示第3张抬手关键帧释放。")]
    public int releaseFrame = 2;
    public PlayerSkillFlight flight;
    public Sprite projectile;
    [Min(.05f)] public float flightSeconds = .6f;
    [Min(.05f)] public float projectileHeight = .6f;
    [Min(0)] public float arcHeight = 2;
    public Vector2 handAnchor = new Vector2(.78f, .6f);
    [Min(.1f)] public float dropHeight = 4;
    public float spinDegrees = 360;
}

[CreateAssetMenu(menuName = "Life Journey/Player Skill Settings")]
public class PlayerSkillSettings : ScriptableObject
{
    public PlayerSkillDefinition[] skills;
    public PlayerSkillDefinition Find(string routeId)
        => Array.Find(skills ?? new PlayerSkillDefinition[0], s => s != null && s.routeId == routeId);
}

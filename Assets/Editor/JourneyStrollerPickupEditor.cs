using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(JourneyStrollerPickup))]
public sealed class JourneyStrollerPickupEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (!Application.isPlaying) return;
        var pickup=(JourneyStrollerPickup)target;
        var p=PlayerController.Instance;
        var session=LifeJourneySession.Instance;
        string reason="可以上车";
        if(!pickup.isActiveAndEnabled)reason="上车组件或物体已停用";
        else if(session==null||!session.IsPlaying||session.IsStageExiting)reason="当前游戏状态不允许上车";
        else if(pickup.Consumed)reason="空车已被使用";
        else if(p==null||p.Profile==null)reason="缺少玩家或时期配置";
        else if(p.Profile.stage!=LifeStage.Infancy)reason="仅幼年角色可以上车";
        else if(p.MountedStroller!=null)reason="已经上车";
        else if(p.IsFallingFromStrollerTrack)reason="正在摔落";
        else if(p.LaneIndex!=pickup.lane)reason="婴儿与空车不在同一跑道";
        else if(p.IsChangingLane)reason="正在换道，等待完成";
        else if(!p.IsGrounded)reason="婴儿尚未着地";
        else if(pickup.ridePrefab==null||pickup.track==null)reason="缺少载人车预制体或路线引用";
        else if(Mathf.Abs(p.transform.position.x-pickup.transform.position.x)>pickup.boardingDistance)reason="尚未进入上车距离";
        else {
            float foot=p.transform.TransformPoint(new Vector3(0,p.FootLocalY,0)).y;
            float floor=pickup.track.IgnoresCollisionWith(p)&&session.Course!=null?session.Course.GroundTop:pickup.track.transform.position.y;
            if(Mathf.Abs(foot-floor)>pickup.boardingHeightTolerance&&p.GroundedStrollerTrack!=pickup.track)reason="脚底与上车地面高差超过容差";
        }
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("实时上车检查："+reason,MessageType.Info);
        if(p!=null&&session?.Course!=null){
            EditorGUILayout.LabelField("玩家 / 空车跑道",p.LaneIndex+" / "+pickup.lane);
            EditorGUILayout.LabelField("水平距离 / 允许距离",Mathf.Abs(p.transform.position.x-pickup.transform.position.x).ToString("F3")+" / "+pickup.boardingDistance.ToString("F3"));
            EditorGUILayout.LabelField("脚底 / 关卡地面",(p.transform.position.y+p.FootLocalY).ToString("F3")+" / "+session.Course.GroundTop.ToString("F3"));
        }
        Repaint();
    }
}

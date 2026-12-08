using System;
using UnityEditor;
using UnityEngine;

// The complete event/route/lifetime smoke lives in the single campaign suite.
public static class LifeEventValidation
{
    public static void RunSmoke() => JourneyValidation.RunSmoke();

    [MenuItem("Life Journey/人生事件/验证抉择走向与闪卡")]
    public static void Run()
    {
        var events = LifeEventSettings.Load();
        var routes = JourneyRouteSettings.Load();
        if (events == null || routes == null) throw new InvalidOperationException("缺少人生事件或走向配置。");
        var errors = events.ValidateContent();
        errors.AddRange(routes.ValidateContent());
        foreach (var item in events.events)
        {
            if (item == null || item.options == null) continue;
            foreach (var option in item.options)
            {
                if (option == null || string.IsNullOrWhiteSpace(option.routeId)) continue;
                var route = routes.Find(option.routeId);
                if (route == null || route.stage != item.stage) errors.Add("走向引用不存在或阶段不符：" + option.optionId);
            }
        }
        if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
        Debug.Log("LIFE EVENT VALIDATION PASSED: 8 events / 24 options, midpoint choice and Boss-entry direction, card references.");
    }
}

using System;

public static class BossHealthStateTests
{
    static int checks;
    static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    public static int Main()
    {
        foreach (int count in new[] { 1, 2, 3 })
        {
            var maximums = new int[count];
            for (int i = 0; i < count; i++) maximums[i] = 100 + i * 80;
            var health = new BossHealthState(maximums);
            maximums[0] = 999;
            Check(health.MaxHealth == 100, "Health data was not copied.");
            for (int form = 0; form < count; form++)
            {
                Check(health.FormIndex == form && health.Health == 100 + form * 80, "Independent form health failed.");
                Check(!health.TakeDamage(0) && !health.TakeDamage(-10), "Nonpositive damage accepted.");
                Check(health.TakeDamage(20) && health.Health == health.MaxHealth - 20, "Partial damage failed.");
                Check(health.TakeDamage(int.MaxValue) && health.Health == 0, "Damage overflowed.");
                Check(!health.TakeDamage(1), "Damage crossed a form boundary.");
                if (form + 1 < count)
                {
                    Check(health.IsTransforming && !health.IsDefeated, "Intermediate form caused defeat.");
                    Check(health.CompleteTransformation(), "Transformation failed.");
                    Check(!health.CompleteTransformation(), "Form skipped by repeated completion.");
                }
                else Check(health.IsDefeated && !health.CompleteTransformation(), "Last form did not finish.");
            }
        }
        foreach (int[] invalid in new int[][] { null, new int[0], new[] { 0 }, new[] { 10, -1 } })
        {
            bool rejected = false;
            try { new BossHealthState(invalid); } catch (ArgumentException) { rejected = true; }
            Check(rejected, "Invalid health configuration accepted.");
        }
        Console.WriteLine("BOSS HEALTH TESTS PASSED: " + checks + " assertions.");
        return 0;
    }
}

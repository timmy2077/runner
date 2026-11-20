using System;

// Pure health rules. Damage never spills into the next form.
public sealed class BossHealthState
{
    readonly int[] maximums;
    public int FormIndex { get; private set; }
    public int FormCount => maximums.Length;
    public int Health { get; private set; }
    public int MaxHealth => maximums[FormIndex];
    public bool IsTransforming { get; private set; }
    public bool IsDefeated { get; private set; }
    public bool CanTakeDamage => !IsTransforming && !IsDefeated;

    public BossHealthState(int[] formHealth)
    {
        if (formHealth == null || formHealth.Length == 0)
            throw new ArgumentException("A Boss needs at least one form.", nameof(formHealth));
        maximums = (int[])formHealth.Clone();
        foreach (int value in maximums)
            if (value <= 0) throw new ArgumentException("Every form needs positive health.", nameof(formHealth));
        Health = MaxHealth;
    }

    public bool TakeDamage(int amount)
    {
        if (amount <= 0 || !CanTakeDamage) return false;
        Health = amount >= Health ? 0 : Health - amount;
        if (Health == 0)
        {
            IsTransforming = FormIndex + 1 < FormCount;
            IsDefeated = !IsTransforming;
        }
        return true;
    }

    public bool CompleteTransformation()
    {
        if (!IsTransforming) return false;
        FormIndex++;
        Health = MaxHealth;
        IsTransforming = false;
        return true;
    }
}

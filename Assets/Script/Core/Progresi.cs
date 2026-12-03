using UnityEngine;

// Level karakter dari EXP. Level 2 = 100 EXP, level 3 = 300, level 4 = 600, level 5 = 1000, dst.
public static class Progresi
{
    public const int LevelMaks = 20;

    public static int ExpUntukLevel(int level)
    {
        if (level <= 1) return 0;
        return 50 * (level - 1) * level;
    }

    public static int Level(int exp)
    {
        int l = 1;
        while (l < LevelMaks && exp >= ExpUntukLevel(l + 1)) l++;
        return l;
    }

    public static int Level()
    {
        return Level(ProfileService.Current.exp);
    }

    public static string Ringkas()
    {
        int exp = ProfileService.Current.exp;
        int l = Level(exp);
        if (l >= LevelMaks) return "Level " + l + " (maks)";
        return "Level " + l + "  |  EXP " + exp + "/" + ExpUntukLevel(l + 1);
    }
}

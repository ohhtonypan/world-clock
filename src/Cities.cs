using System;
using System.Collections.Generic;
using System.IO;

/// <summary>一个城市/地区：显示名称 + Windows 时区 ID。</summary>
public sealed class City
{
    public readonly string Name;
    public readonly string Id;

    public City(string name, string id)
    {
        Name = name;
        Id = id;
    }
}

/// <summary>
/// ============================================================
///   ★ 想显示你自己的国家/城市？只改下面这张表就行 ★
/// ------------------------------------------------------------
///   1. 每行一个城市：new City("显示名", "Windows 时区 ID")
///   2. 第一行是程序默认显示的城市
///   3. 时区 ID 必须是 Windows 的 ID（不是 IANA 的），查法见 README
///   4. 改完运行 build.ps1 重新编译即可
/// ============================================================
/// </summary>
public static class CityCatalog
{
    public static readonly City[] All = new City[]
    {
        // 显示名           Windows 时区 ID
        new City("墨西哥城", "Central Standard Time (Mexico)"),   // 默认显示的城市
        new City("北京", "China Standard Time"),
        new City("香港", "China Standard Time"),
        new City("台北", "Taipei Standard Time"),
        new City("东京", "Tokyo Standard Time"),
        new City("首尔", "Korea Standard Time"),
        new City("新加坡", "Singapore Standard Time"),
        new City("曼谷", "SE Asia Standard Time"),
        new City("新德里", "India Standard Time"),
        new City("迪拜", "Arabian Standard Time"),
        new City("莫斯科", "Russian Standard Time"),
        new City("柏林", "W. Europe Standard Time"),
        new City("巴黎", "Romance Standard Time"),
        new City("伦敦", "GMT Standard Time"),
        new City("纽约", "Eastern Standard Time"),
        new City("芝加哥", "Central Standard Time"),
        new City("丹佛", "Mountain Standard Time"),
        new City("洛杉矶", "Pacific Standard Time"),
        new City("圣保罗", "E. South America Standard Time"),
        new City("悉尼", "AUS Eastern Standard Time"),
        new City("奥克兰", "New Zealand Standard Time")
    };
}

/// <summary>
/// 读取城市列表。优先使用 exe 旁边的 cities.txt（无需重新编译），
/// 没有该文件时回退到 <see cref="CityCatalog"/> 里写死的表。
/// 所有时区 ID 都会先校验，写错的条目会被自动跳过而不是让程序崩溃。
/// </summary>
public static class CityStore
{
    public static List<City> Load(string overrideFile)
    {
        List<City> result = new List<City>();

        if (!string.IsNullOrEmpty(overrideFile) && File.Exists(overrideFile))
        {
            try
            {
                foreach (string raw in File.ReadAllLines(overrideFile))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("//")) continue;

                    int sep = line.IndexOf('|');
                    if (sep <= 0) continue;

                    string name = line.Substring(0, sep).Trim();
                    string id = line.Substring(sep + 1).Trim();
                    if (name.Length == 0 || id.Length == 0) continue;
                    if (!IsValid(id)) continue;

                    result.Add(new City(name, id));
                }
            }
            catch { }
        }

        if (result.Count > 0) return result;

        foreach (City c in CityCatalog.All)
        {
            if (IsValid(c.Id)) result.Add(c);
        }

        if (result.Count == 0) result.Add(new City("北京", "China Standard Time"));
        return result;
    }

    static bool IsValid(string id)
    {
        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(id);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

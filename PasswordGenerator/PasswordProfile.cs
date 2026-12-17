using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PasswordGenerator;

public sealed record CharacterRule(int Count, string? Characters);

public sealed record PasswordProfile(string Name, List<CharacterRule> Rules)
{
    public static PasswordProfile Default => new("標準", [
        new(3, "0123456789"),
        new(3, "ABCDEFGHIJKLMNOPQRSTUVWXYZ"),
        new(3, "abcdefghijklmnopqrstuvwxyz"),
        new(3, "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~"),
        new(8, null)
    ]);

    public string? Validate()
    {
        if (string.IsNullOrWhiteSpace(Name)) return "設定名を入力してください。";
        if (Rules is null || Rules.Count == 0) return "使用文字を追加してください。";
        long available = 0, length = 0;
        for (int i = 0; i < Rules.Count; i++)
        {
            var rule = Rules[i];
            string prefix = $"{i + 1}行目：";
            if (rule is null || rule.Count < 0) return prefix + "文字数は0以上で指定してください。";
            if (rule.Characters is string chars)
            {
                if (chars.Length == 0 || chars.Contains('\n') || chars.Contains('\r'))
                    return prefix + "改行を含まない候補文字を入力してください。";
                int size = chars.EnumerateRunes().Count();
                if (rule.Count > size) return prefix + $"候補は{size}文字です。";
                available += size;
            }
            else if (rule.Count == 0 || rule.Count > available)
                return prefix + "全候補から選ぶ文字数は1以上、上の行の候補数以内で指定してください。";
            length += rule.Count;
        }
        return length switch
        {
            0 => "合計文字数を1以上にしてください。",
            > 4096 => "合計文字数の上限は4096です。",
            _ => null
        };
    }

    public static PasswordProfile Import(string text, string fileName)
    {
        PasswordProfile profile;
        if (text.TrimStart().StartsWith('{') || fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            profile = JsonSerializer.Deserialize(text, ProfileJson.Default.PasswordProfile)
                ?? throw new FormatException("設定が空です。");
        }
        else
        {
            profile = new(Path.GetFileNameWithoutExtension(fileName), []);
            using var reader = new StringReader(text);
            int number = 0;
            while (reader.ReadLine() is string line)
            {
                number++;
                if (string.IsNullOrWhiteSpace(line)) continue;
                var parts = line.Split(' ', 2);
                if (!int.TryParse(parts[0], out int count))
                    throw new FormatException($"{number}行目：先頭に文字数を指定してください。");
                profile.Rules.Add(new(count, parts.Length == 2 ? parts[1] : null));
            }
        }
        if (profile.Validate() is string error) throw new FormatException(error);
        return profile;
    }

    public string Generate()
    {
        if (Validate() is string error) throw new FormatException(error);
        var all = string.Concat(Rules.Select(r => r.Characters)).EnumerateRunes().ToArray();
        var result = new List<Rune>();
        foreach (var rule in Rules)
        {
            // 旧版と同様に、同じ行では同じ候補位置を二度選ばない。
            var pool = rule.Characters is string chars ? chars.EnumerateRunes().ToArray() : all;
            for (int i = 0; i < rule.Count; i++)
            {
                int j = RandomNumberGenerator.GetInt32(i, pool.Length);
                (pool[i], pool[j]) = (pool[j], pool[i]);
                result.Add(pool[i]);
            }
        }
        var password = result.ToArray();
        RandomNumberGenerator.Shuffle<Rune>(password);
        return string.Concat(password);
    }
}

[JsonSerializable(typeof(PasswordProfile))]
[JsonSerializable(typeof(List<PasswordProfile>))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true, WriteIndented = true)]
internal partial class ProfileJson : JsonSerializerContext { }
